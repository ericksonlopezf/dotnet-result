// Copyright © Erickson Lopez. MIT License.
using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using AwesomeAssertions;
using Xunit;

namespace EricksonLopez.Result.OpenTelemetry.Tests;

public sealed class OpenTelemetryBranchCoverageTests
{
    [Fact]
    public void ResultActivityExtensions_And_ResultMetrics_CoverOptionsRetryabilityAndCardinalityOverflowBranches()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = static s => s.Name == "OTel.BranchSuite",
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        using var source = new ActivitySource("OTel.BranchSuite");

        var traceOpts = new ResultTraceOptions
        {
            IncludeErrorDescriptionInStatus = true,
            SetOkStatusOnSuccess = true,
            RecordClientErrorsAsActivityError = true
        };

        using (var spanOk = source.StartActivity("OpOk"))
        {
            Result.Success().TraceOutcome("OpOk", targetActivity: spanOk, metrics: null, options: traceOpts);
            spanOk!.Status.Should().Be(ActivityStatusCode.Ok);
        }

        using (var spanPerm = source.StartActivity("OpPerm"))
        {
            var permErr = Error.Custom(
                "Client.Val",
                "Detailed client description",
                ErrorType.Validation,
                ErrorSeverity.Warning,
                ErrorRetryability.Permanent);
            Result.Failure(permErr).TraceOutcome("OpPerm", targetActivity: spanPerm, metrics: null, options: traceOpts);
            spanPerm!.Status.Should().Be(ActivityStatusCode.Error);
            spanPerm.StatusDescription.Should().Be("Detailed client description");
        }

        using (var spanUnknownEnum = source.StartActivity("OpEnum", ActivityKind.Client))
        {
            var rawErr = Error.Custom(
                "Raw.Enum",
                "Desc",
                unchecked((ErrorType)999),
                unchecked((ErrorSeverity)999),
                unchecked((ErrorRetryability)999));
            Result.Failure(rawErr).TraceOutcome("OpEnum");
            spanUnknownEnum!.Status.Should().Be(ActivityStatusCode.Error);
        }

        // Instance ResultMetrics cardinality guard: whitespace/empty tags + >10 distinct codes overflow to _OTHER
        using var meter = new Meter("OTel.BranchMeter");
        using var metrics = new ResultMetrics(meter, ownsMeter: true, maxDistinctErrorCodes: 8);
        metrics.MaxDistinctErrorCodes.Should().Be(8);
        metrics.TrackSuccess("   ");
        metrics.TrackFailure("", "   ", "validation");
        for (int i = 0; i < 16; i++)
        {
            metrics.TrackFailure($"Op_{i}", $"Err.Code.{i}", "failure");
        }

        // Uninitialized Result and Result<T> TraceOutcome with null and non-null Activity & metrics
        Activity.Current = null;
        Result uninit = default;
        Result<int> uninitT = default;
        uninit.TraceOutcome("UninitNoSpan", targetActivity: null, metrics: null, options: null);
        uninitT.TraceOutcome("UninitTNoSpan", targetActivity: null, metrics: null, options: null);
        using (var spanUninit = source.StartActivity("OpUninit"))
        {
            uninit.TraceOutcome("UninitSpan", targetActivity: spanUninit, metrics: metrics, options: traceOpts);
            uninitT.TraceOutcome("UninitTSpan", targetActivity: spanUninit, metrics: metrics, options: traceOpts);
            spanUninit!.Status.Should().Be(ActivityStatusCode.Error);
        }

        // Verify MeterListener emitted exact tags, overflow cap, maxLength 128 boundary, Activity status thresholds, and DI maxDistinct guard
        var recordedTags = new System.Collections.Generic.List<(string? Op, string? Outcome, string? Type, string? Code)>();
        using var meterListener = new MeterListener
        {
            InstrumentPublished = (inst, l) =>
            {
                if (inst.Meter.Name == "OTel.ListenerMeter") l.EnableMeasurementEvents(inst);
            }
        };
        meterListener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            string? op = null, outcome = null, type = null, code = null;
            foreach (var kv in tags)
            {
                if (kv.Key == "ericksonlopez.result.operation.name") op = kv.Value?.ToString();
                else if (kv.Key == "ericksonlopez.result.outcome") outcome = kv.Value?.ToString();
                else if (kv.Key == "error.type") type = kv.Value?.ToString();
                else if (kv.Key == "ericksonlopez.result.error.code") code = kv.Value?.ToString();
            }
            recordedTags.Add((op, outcome, type, code));
        });
        meterListener.Start();

        using var listenerMeter = new Meter("OTel.ListenerMeter");
        using var listenerMetrics = new ResultMetrics(listenerMeter, ownsMeter: true, maxDistinctErrorCodes: 2);
        listenerMetrics.TrackFailure(" ", "", "");
        listenerMetrics.TrackFailure("Op1", "Code1", "failure");
        listenerMetrics.TrackFailure("Op1", "Code1", "failure"); // cached hit
        listenerMetrics.TrackFailure("Op2", "Code2", new string('x', 129));
        listenerMetrics.TrackFailure("Op3", "Code3", "failure"); // overflows op & code to __other__
        listenerMetrics.TrackFailure("Op1", "Code1", "failure"); // existing keys still allowed even when count == cap

        recordedTags[0].Should().Be((ResultMetrics.OverflowTagValue, "failure", ResultMetrics.OverflowTagValue, ResultMetrics.OverflowTagValue));
        recordedTags[3].Type!.Length.Should().Be(ResultMetrics.MaxTagValueLength);
        recordedTags[4].Op.Should().Be(ResultMetrics.OverflowTagValue);
        recordedTags[4].Code.Should().Be(ResultMetrics.OverflowTagValue);
        recordedTags[5].Op.Should().Be("Op1");
        recordedTags[5].Code.Should().Be("Code1");

        // Verify exact 128-char identity preservation & >128-char ReadOnlySpan<char> AlternateLookup canonical interning + overflow cap
        using var spanLookupMetrics = new ResultMetrics(listenerMeter, ownsMeter: false, maxDistinctErrorCodes: 2);
        string exact128Op = new('A', ResultMetrics.MaxTagValueLength);
        string exact128Code = new('B', ResultMetrics.MaxTagValueLength);
        string longOpA = new string('L', ResultMetrics.MaxTagValueLength) + "_suffix1";
        string longOpB = new string('L', ResultMetrics.MaxTagValueLength) + "_suffix2";
        string longCodeA = new string('C', ResultMetrics.MaxTagValueLength) + "_suffix1";
        string longCodeB = new string('C', ResultMetrics.MaxTagValueLength) + "_suffix2";
        string overflowLongOp = new string('Z', ResultMetrics.MaxTagValueLength + 10);
        string overflowLongCode = new string('Y', ResultMetrics.MaxTagValueLength + 10);

        int baseIdx = recordedTags.Count;
        spanLookupMetrics.TrackFailure(exact128Op, exact128Code, "failure");
        spanLookupMetrics.TrackFailure(longOpA, longCodeA, "failure");
        spanLookupMetrics.TrackFailure(longOpB, longCodeB, "failure"); // hits ReadOnlySpan<char> AlternateLookup on truncated 128-char prefix
        spanLookupMetrics.TrackFailure(overflowLongOp, overflowLongCode, "failure"); // capped without allocating substring

        Assert.Same(exact128Op, recordedTags[baseIdx].Op);
        Assert.Same(exact128Code, recordedTags[baseIdx].Code);
        Assert.Equal(ResultMetrics.MaxTagValueLength, recordedTags[baseIdx + 1].Op!.Length);
        Assert.Same(recordedTags[baseIdx + 1].Op, recordedTags[baseIdx + 2].Op);
        Assert.Same(recordedTags[baseIdx + 1].Code, recordedTags[baseIdx + 2].Code);
        recordedTags[baseIdx + 3].Op.Should().Be(ResultMetrics.OverflowTagValue);
        recordedTags[baseIdx + 3].Code.Should().Be(ResultMetrics.OverflowTagValue);

        Result.Failure(Error.Custom("T.Info", "D", ErrorType.Validation, ErrorSeverity.Info)).TraceOutcome("OpInfo", targetActivity: null);
        using (var spanEq = source.StartActivity("OpEq", ActivityKind.Internal))
        {
            // ErrorSeverity.Error (exact boundary == Error) marks span as Error even for non-Failure ErrorType
            Result.Failure(Error.Custom("Val.Err", "D", ErrorType.Validation, ErrorSeverity.Error)).TraceOutcome("OpVal", targetActivity: spanEq);
            spanEq!.Status.Should().Be(ActivityStatusCode.Error);
            spanEq.GetTagItem("ericksonlopez.result.error.retryability").Should().Be("not_applicable");
        }
        using (var spanInfoFail = source.StartActivity("OpInfoFail", ActivityKind.Internal))
        {
            Result.Failure(Error.Custom("Fail.Info", "D", ErrorType.Failure, ErrorSeverity.Info, ErrorRetryability.Transient))
                .TraceOutcome("OpFailInfo", targetActivity: spanInfoFail);
            spanInfoFail!.Status.Should().Be(ActivityStatusCode.Error);
            spanInfoFail.GetTagItem("ericksonlopez.result.error.retryability").Should().Be("transient");
        }
        using (var spanNoErr = source.StartActivity("OpValInfo", ActivityKind.Internal))
        {
            Result.Failure(Error.Custom("Val.Info", "D", ErrorType.Validation, ErrorSeverity.Info, ErrorRetryability.Permanent))
                .TraceOutcome("OpValInfo", targetActivity: spanNoErr);
            spanNoErr!.Status.Should().Be(ActivityStatusCode.Unset);
            spanNoErr.GetTagItem("ericksonlopez.result.error.retryability").Should().Be("permanent");
        }
        using var uninitMetrics = new ResultMetrics(listenerMeter, ownsMeter: false, maxDistinctErrorCodes: 10);
        using (var spanUninitCheck = source.StartActivity("OpUninitTags"))
        {
            uninit.TraceOutcome("UninitOp", targetActivity: spanUninitCheck, metrics: uninitMetrics);
            uninitT.TraceOutcome("UninitTOp", targetActivity: spanUninitCheck, metrics: uninitMetrics);
            recordedTags.Should().Contain(t => t.Code == "Result.Uninitialized" && t.Type == "uninitialized");
        }

        Assert.Throws<ArgumentOutOfRangeException>("maxDistinctErrorCodes", () => new ResultMetrics(listenerMeter, ownsMeter: false, maxDistinctErrorCodes: 0));
        var svc = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        Assert.Throws<ArgumentOutOfRangeException>("maxDistinctErrorCodes", () => svc.AddResultMetrics(0));
    }
}
