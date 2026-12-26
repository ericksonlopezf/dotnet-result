// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;

namespace EricksonLopez.Result.Serialization.Generators;

/// <summary>
/// Represents a JsonSerializerContext class that has Result&lt;T&gt; types registered via
/// [JsonSerializable] attributes. Implemented as a readonly record struct so that incremental
/// generator equality checks work correctly across syntax edits, nested containing types, and accessibility changes.
/// </summary>
internal readonly record struct ContextInfo(
    string ClassName,
    string ExtensionClassPrefix,
    string FullyQualifiedClassName,
    string? Namespace,
    bool IsPublic,
    ImmutableArray<ResultTypeInfo> ResultValueTypes) : IEquatable<ContextInfo>
{
    public bool Equals(ContextInfo other)
    {
        if (ClassName != other.ClassName ||
            ExtensionClassPrefix != other.ExtensionClassPrefix ||
            FullyQualifiedClassName != other.FullyQualifiedClassName ||
            Namespace != other.Namespace ||
            IsPublic != other.IsPublic)
        {
            return false;
        }

        if (ResultValueTypes.Length != other.ResultValueTypes.Length)
        {
            return false;
        }

        for (int i = 0; i < ResultValueTypes.Length; i++)
        {
            if (ResultValueTypes[i] != other.ResultValueTypes[i])
            {
                return false;
            }
        }

        return true;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = hash * 31 + ClassName.GetHashCode();
            hash = hash * 31 + ExtensionClassPrefix.GetHashCode();
            hash = hash * 31 + FullyQualifiedClassName.GetHashCode();
            hash = hash * 31 + (Namespace?.GetHashCode() ?? 0);
            hash = hash * 31 + (IsPublic ? 1 : 0);
            foreach (var t in ResultValueTypes)
            {
                hash = hash * 31 + t.GetHashCode();
            }

            return hash;
        }
    }
}
