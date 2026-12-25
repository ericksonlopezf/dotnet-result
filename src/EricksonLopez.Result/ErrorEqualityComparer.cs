// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;

namespace EricksonLopez.Result;

/// <summary>
/// Provides <see cref="IEqualityComparer{T}"/> implementations for <see cref="Error"/>.
/// </summary>
/// <remarks>
/// <para>
/// By default, <see cref="Error.Equals(Error?)"/> performs semantic equality based on
/// <see cref="Error.Code"/>, <see cref="Error.Description"/>, <see cref="Error.Type"/>,
/// <see cref="Error.Severity"/>, <see cref="Error.Retryability"/>, and <see cref="Error.InnerErrors"/>.
/// Use <see cref="Strict"/> when you need full structural equality including
/// <see cref="Error.TraceId"/>, <see cref="Error.CorrelationId"/>, <see cref="Error.DescriptionKey"/>,
/// <see cref="Error.InnerErrors"/>, and <see cref="Error.Metadata"/>.
/// </para>
/// <para>
/// Example usage with collections:
/// <code>
/// var set = new HashSet&lt;Error&gt;(ErrorEqualityComparer.Strict);
/// var dict = new Dictionary&lt;Error, int&gt;(ErrorEqualityComparer.Strict);
/// </code>
/// </para>
/// </remarks>
public static class ErrorEqualityComparer
{
    /// <summary>
    /// Gets an <see cref="IEqualityComparer{T}"/> that uses <see cref="Error.Equals(Error?)"/>
    /// for semantic (Code, Description, Type, Severity, Retryability, InnerErrors) equality.
    /// </summary>
    public static IEqualityComparer<Error> Default { get; } = new DefaultErrorComparer();

    /// <summary>
    /// Gets an <see cref="IEqualityComparer{T}"/> that uses <see cref="Error.StrictEquals"/>
    /// for deep structural equality including all fields (TraceId, CorrelationId,
    /// DescriptionKey, InnerErrors, Metadata) beyond those covered by shallow equality.
    /// </summary>
    public static IEqualityComparer<Error> Strict { get; } = new StrictErrorComparer();

    private sealed class DefaultErrorComparer : IEqualityComparer<Error>
    {
        public bool Equals(Error? x, Error? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;
            return x.Equals(y);
        }

        public int GetHashCode(Error obj)
        {
            ArgumentNullException.ThrowIfNull(obj);
            return obj.GetHashCode();
        }
    }

    private sealed class StrictErrorComparer : IEqualityComparer<Error>
    {
        public bool Equals(Error? x, Error? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;
            return x.StrictEquals(y);
        }

        public int GetHashCode(Error obj)
        {
            ArgumentNullException.ThrowIfNull(obj);

            var hashCode = new HashCode();
            hashCode.Add(obj.Code, System.StringComparer.Ordinal);
            hashCode.Add(obj.Description, System.StringComparer.Ordinal);
            hashCode.Add<ErrorType>(obj.Type);
            hashCode.Add<ErrorSeverity>(obj.Severity);
            hashCode.Add<ErrorRetryability>(obj.Retryability);
            hashCode.Add<string?>(obj.DescriptionKey, System.StringComparer.Ordinal);
            hashCode.Add<string?>(obj.TraceId, System.StringComparer.Ordinal);
            hashCode.Add<string?>(obj.CorrelationId, System.StringComparer.Ordinal);

            if (obj.HasInnerErrors)
            {
                var inners = obj.InnerErrors;
                hashCode.Add<int>(inners.Length);
                for (int i = 0; i < inners.Length; i++)
                {
                    var inner = inners[i];
                    hashCode.Add(inner.Code, System.StringComparer.Ordinal);
                    hashCode.Add<ErrorType>(inner.Type);
                }
            }

            if (obj.HasMetadata)
            {
                // Sort keys ordinally using a pooled buffer so that ImmutableDictionary instances
                // constructed in different insertion orders always produce identical hash codes
                // with zero heap allocations.
                var metadata = obj.Metadata;
                int count = metadata.Count;
                hashCode.Add<int>(count);

                string[] rentedKeys = System.Buffers.ArrayPool<string>.Shared.Rent(count);
                try
                {
                    int idx = 0;
                    foreach (var key in metadata.Keys)
                    {
                        rentedKeys[idx++] = key;
                    }

                    Array.Sort(rentedKeys, 0, count, System.StringComparer.Ordinal);

                    for (int i = 0; i < count; i++)
                    {
                        string key = rentedKeys[i];
                        hashCode.Add(key, System.StringComparer.Ordinal);
                        object? val = metadata[key];
                        int valHash = val is null ? 0 : val.GetHashCode();
                        hashCode.Add<int>(valHash);
                    }
                }
                finally
                {
                    // Stryker disable once Statement,Boolean : ArrayPool cleanup
                    System.Buffers.ArrayPool<string>.Shared.Return(rentedKeys, clearArray: true);
                }
            }

            return hashCode.ToHashCode();
        }
    }
}


