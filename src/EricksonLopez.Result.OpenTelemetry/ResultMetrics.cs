// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading;

namespace EricksonLopez.Result.OpenTelemetry;

/// <summary>
/// Provides OpenTelemetry metrics instrumentation for Result outcomes with bounded tag cardinality.
/// </summary>
public sealed class ResultMetrics : IDisposable
{
    /// <summary>Represents the OpenTelemetry Meter name for all Result metrics.</summary>
    public const string MeterName = "EricksonLopez.Result";

    /// <summary>Represents the default maximum number of distinct error codes or operation names tracked before overflowing to <see cref="OverflowTagValue"/>.</summary>
    public const int DefaultMaxDistinctErrorCodes = 256;

    /// <summary>Represents the maximum length of any single metric tag string dimension.</summary>
    public const int MaxTagValueLength = 128;

    /// <summary>Represents the sentinel tag value emitted when distinct tag cardinality exceeds <see cref="MaxDistinctErrorCodes"/>.</summary>
    public const string OverflowTagValue = "__other__";

    /// <summary>
    /// Gets the compile-time version string of the OpenTelemetry package (reflection-free per ADR-015).
    /// </summary>
    internal const string AssemblyVersion = "4.0.0";

    private static readonly Lock StaticLock = new();
    private static Meter? _staticMeter;
    private static Counter<long>? _staticOperationsCounter;
    private static CardinalityGuard _staticErrorCodeGuard = new(DefaultMaxDistinctErrorCodes);
    private static CardinalityGuard _staticOperationGuard = new(DefaultMaxDistinctErrorCodes);
    private static int _initializationMode;

    private readonly Counter<long> _operationsCounter;
    private readonly Meter? _ownedMeter;
    private readonly CardinalityGuard _errorCodeGuard;
    private readonly CardinalityGuard _operationGuard;
    private volatile bool _disposed;

    /// <summary>
    /// Gets the maximum number of distinct error codes tracked by this instance before overflowing to <see cref="OverflowTagValue"/>.
    /// </summary>
    public int MaxDistinctErrorCodes { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultMetrics"/> class using an externally provided <see cref="Meter"/>.
    /// </summary>
    /// <param name="meter">The meter to create instruments on.</param>
    /// <param name="ownsMeter">When <see langword="true"/>, disposes <paramref name="meter"/> on <see cref="Dispose"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="meter"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="ownsMeter"/> is <see langword="false"/> and static metrics mode is already active.</exception>
    public ResultMetrics(Meter meter, bool ownsMeter = true)
        : this(meter, ownsMeter, DefaultMaxDistinctErrorCodes)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultMetrics"/> class with an explicit distinct tag cardinality cap.
    /// </summary>
    /// <param name="meter">The meter to create instruments on.</param>
    /// <param name="ownsMeter">When <see langword="true"/>, disposes <paramref name="meter"/> on <see cref="Dispose"/>.</param>
    /// <param name="maxDistinctErrorCodes">Maximum distinct error codes and operation names tracked before collapsing to <see cref="OverflowTagValue"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="meter"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxDistinctErrorCodes"/> is less than or equal to zero.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="ownsMeter"/> is <see langword="false"/> and static metrics mode is already active.</exception>
    public ResultMetrics(Meter meter, bool ownsMeter, int maxDistinctErrorCodes)
    {
        ArgumentNullException.ThrowIfNull(meter);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDistinctErrorCodes);

        if (!ownsMeter && Interlocked.CompareExchange(ref _initializationMode, 2, 0) == 1)
        {
            throw new InvalidOperationException("Cannot initialize DI ResultMetrics because static mode is already active. Mixing both modes causes double-counting.");
        }

        MaxDistinctErrorCodes = maxDistinctErrorCodes;
        _errorCodeGuard = new CardinalityGuard(maxDistinctErrorCodes);
        _operationGuard = new CardinalityGuard(maxDistinctErrorCodes);
        _operationsCounter = CreateOperationsCounter(meter);
        _ownedMeter = ownsMeter ? meter : null;
    }

    /// <summary>Records a success outcome using the instance meter.</summary>
    /// <param name="operationName">The logical operation name recorded as a bounded dimension tag.</param>
    /// <exception cref="ObjectDisposedException">This <see cref="ResultMetrics"/> instance has already been disposed.</exception>
    public void TrackSuccess(string operationName)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var boundedOperation = _operationGuard.Normalize(operationName);
        _operationsCounter.Add(1, new TagList
        {
            { "ericksonlopez.result.operation.name", boundedOperation },
            { "ericksonlopez.result.outcome", "success" }
        });
    }

    /// <summary>Records a failure outcome using the instance meter with bounded tag cardinality.</summary>
    /// <param name="operationName">The logical operation name recorded as a bounded dimension tag.</param>
    /// <param name="errorCode">The domain error code recorded as a bounded dimension tag.</param>
    /// <param name="errorType">The error category string recorded on the <c>error.type</c> tag.</param>
    /// <exception cref="ObjectDisposedException">This <see cref="ResultMetrics"/> instance has already been disposed.</exception>
    public void TrackFailure(string operationName, string errorCode, string errorType)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var boundedOperation = _operationGuard.Normalize(operationName);
        var boundedErrorCode = _errorCodeGuard.Normalize(errorCode);
        var boundedErrorType = TruncateTag(errorType);

        _operationsCounter.Add(1, new TagList
        {
            { "ericksonlopez.result.operation.name", boundedOperation },
            { "ericksonlopez.result.outcome", "failure" },
            { "error.type", boundedErrorType },
            { "ericksonlopez.result.error.code", boundedErrorCode }
        });
    }

    /// <summary>
    /// Releases the underlying <see cref="Meter"/> when this instance owns it and marks this metrics tracker as disposed.
    /// </summary>
    /// <remarks>
    /// Calling this method multiple times is safe and idempotent. When created with <c>ownsMeter: false</c>
    /// (for example via dependency injection), the external <see cref="Meter"/> lifetime is managed by the container.
    /// </remarks>
    public void Dispose()
    {
        _disposed = true;
        _ownedMeter?.Dispose();
    }

    /// <summary>Records a success outcome using the static (non-DI) meter.</summary>
    /// <param name="operationName">The logical operation name recorded as a bounded dimension tag.</param>
    /// <exception cref="InvalidOperationException">Dependency-injected <see cref="ResultMetrics"/> mode is already active.</exception>
    public static void StaticTrackSuccess(string operationName)
    {
        EnsureStaticInstruments();
        var boundedOperation = _staticOperationGuard.Normalize(operationName);
        _staticOperationsCounter!.Add(1, new TagList
        {
            { "ericksonlopez.result.operation.name", boundedOperation },
            { "ericksonlopez.result.outcome", "success" }
        });
    }

    /// <summary>Records a failure outcome using the static (non-DI) meter with bounded tag cardinality.</summary>
    /// <param name="operationName">The logical operation name recorded as a bounded dimension tag.</param>
    /// <param name="errorCode">The domain error code recorded as a bounded dimension tag.</param>
    /// <param name="errorType">The error category string recorded on the <c>error.type</c> tag.</param>
    /// <exception cref="InvalidOperationException">Dependency-injected <see cref="ResultMetrics"/> mode is already active.</exception>
    public static void StaticTrackFailure(string operationName, string errorCode, string errorType)
    {
        EnsureStaticInstruments();
        var boundedOperation = _staticOperationGuard.Normalize(operationName);
        var boundedErrorCode = _staticErrorCodeGuard.Normalize(errorCode);
        var boundedErrorType = TruncateTag(errorType);

        _staticOperationsCounter!.Add(1, new TagList
        {
            { "ericksonlopez.result.operation.name", boundedOperation },
            { "ericksonlopez.result.outcome", "failure" },
            { "error.type", boundedErrorType },
            { "ericksonlopez.result.error.code", boundedErrorCode }
        });
    }

    private static string TruncateTag(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return OverflowTagValue;
        }

        return raw.Length <= MaxTagValueLength ? raw : raw[..MaxTagValueLength];
    }

    private static void EnsureStaticInstruments()
    {
        if (_staticOperationsCounter is not null)
        {
            return;
        }

        lock (StaticLock)
        {
            if (_staticOperationsCounter is not null)
            {
                return;
            }

            if (Interlocked.CompareExchange(ref _initializationMode, 1, 0) == 2)
            {
                throw new InvalidOperationException("Cannot initialize static ResultMetrics because DI mode (services.AddResultMetrics) is already active. Mixing both modes causes double-counting.");
            }

            var meter = new Meter(MeterName, AssemblyVersion);
            var counter = CreateOperationsCounter(meter);

            _staticMeter = meter;
            _staticOperationsCounter = counter;
        }
    }

    private static Counter<long> CreateOperationsCounter(Meter meter) =>
        meter.CreateCounter<long>(
            "ericksonlopez.result.operations",
            unit: "{count}",
            description: "Number of Result outcomes (success and failure).");

    internal static void ResetStaticMeterForTesting()
    {
        lock (StaticLock)
        {
            _staticOperationsCounter = null;
            _staticMeter?.Dispose();
            _staticMeter = null;
            _staticErrorCodeGuard = new CardinalityGuard(DefaultMaxDistinctErrorCodes);
            _staticOperationGuard = new CardinalityGuard(DefaultMaxDistinctErrorCodes);
            _initializationMode = 0;
        }
    }

    internal Meter? OwnedMeterForTesting => _ownedMeter;
    internal static Meter? StaticMeterForTesting => _staticMeter;
    internal static Counter<long>? StaticOperationsCounterForTesting => _staticOperationsCounter;
    internal static Lock StaticLockForTesting => StaticLock;

    private sealed class CardinalityGuard
    {
        private readonly int _maxDistinct;
        private readonly ConcurrentDictionary<string, byte> _seen = new(StringComparer.Ordinal);
        private int _count;

        public CardinalityGuard(int maxDistinct)
        {
            _maxDistinct = maxDistinct;
        }

        public string Normalize(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return OverflowTagValue;
            }

            ReadOnlySpan<char> candidateSpan = raw.AsSpan(0, Math.Min(raw.Length, MaxTagValueLength));
            var lookup = _seen.GetAlternateLookup<ReadOnlySpan<char>>();
            if (lookup.TryGetValue(candidateSpan, out string? existingKey, out _))
            {
                return existingKey;
            }

            if (Volatile.Read(ref _count) >= _maxDistinct)
            {
                return OverflowTagValue;
            }

            string candidate = candidateSpan.Length == raw.Length ? raw : candidateSpan.ToString();
            if (_seen.TryAdd(candidate, 0))
            {
                int newCount = Interlocked.Increment(ref _count);
                if (newCount > _maxDistinct)
                {
                    _seen.TryRemove(candidate, out _);
                    Interlocked.Decrement(ref _count);
                    return OverflowTagValue;
                }
            }

            return candidate;
        }
    }
}
