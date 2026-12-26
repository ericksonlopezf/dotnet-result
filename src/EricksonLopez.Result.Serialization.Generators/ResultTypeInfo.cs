// Copyright © Erickson Lopez. MIT License.
using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace EricksonLopez.Result.Serialization.Generators;

internal readonly struct ResultTypeInfo : IEquatable<ResultTypeInfo>
{
    public readonly string FullyQualifiedName;
    public readonly string TypeInfoPropertyName;
    public readonly string? DiagnosticFilePath;
    public readonly TextSpan DiagnosticSpan;
    public readonly LinePositionSpan DiagnosticLineSpan;

    public ResultTypeInfo(
        string fullyQualifiedName,
        string typeInfoPropertyName,
        string? diagnosticFilePath = null,
        TextSpan diagnosticSpan = default,
        LinePositionSpan diagnosticLineSpan = default)
    {
        FullyQualifiedName = fullyQualifiedName;
        TypeInfoPropertyName = typeInfoPropertyName;
        DiagnosticFilePath = diagnosticFilePath;
        DiagnosticSpan = diagnosticSpan;
        DiagnosticLineSpan = diagnosticLineSpan;
    }

    public Location CreateDiagnosticLocation()
    {
        if (DiagnosticFilePath is null)
            return Location.None;

        return Location.Create(DiagnosticFilePath, DiagnosticSpan, DiagnosticLineSpan);
    }

    public bool Equals(ResultTypeInfo other)
        => FullyQualifiedName == other.FullyQualifiedName
        && TypeInfoPropertyName == other.TypeInfoPropertyName
        && DiagnosticFilePath == other.DiagnosticFilePath
        && DiagnosticSpan.Equals(other.DiagnosticSpan)
        && DiagnosticLineSpan.Equals(other.DiagnosticLineSpan);

    public override bool Equals(object? obj) => obj is ResultTypeInfo other && Equals(other);
    public override int GetHashCode() => (FullyQualifiedName, TypeInfoPropertyName, DiagnosticFilePath, DiagnosticSpan, DiagnosticLineSpan).GetHashCode();

    public static bool operator ==(ResultTypeInfo left, ResultTypeInfo right) => left.Equals(right);
    public static bool operator !=(ResultTypeInfo left, ResultTypeInfo right) => !left.Equals(right);
}
