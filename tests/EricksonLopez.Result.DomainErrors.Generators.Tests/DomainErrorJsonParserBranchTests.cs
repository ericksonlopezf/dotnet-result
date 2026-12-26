// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace EricksonLopez.Result.DomainErrors.Generators.Tests;

public sealed class DomainErrorJsonParserBranchTests
{
    private sealed class InMemoryAdditionalText(string path, string content) : AdditionalText
    {
        public override string Path => path;
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content, Encoding.UTF8);
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, string GeneratedCode) RunGeneratorWithOutput(string json)
    {
        var compilation = CSharpCompilation.Create(
            "TestAsm",
            new[] { CSharpSyntaxTree.ParseText("namespace TestAsm { public class Anchor {} }") },
            new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Error).Assembly.Location)
            },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new DomainErrorsGenerator())
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(new InMemoryAdditionalText("sample.errors.json", json)));
        driver = driver.RunGenerators(compilation);
        var res = driver.GetRunResult();
        string code = string.Join("\n", res.GeneratedTrees.Select(t => t.GetText().ToString()));
        return (res.Diagnostics, code);
    }

    private static ImmutableArray<Diagnostic> RunGenerator(string json) => RunGeneratorWithOutput(json).Diagnostics;

    [Fact]
    public void Parser_HandlesEscapes_NullDefaults_Parameters_FormatBraces_And_RESULT_DOM_004()
    {
        string json = """
        {
          "extraEmptyObj": {},
          "extraEmptyArr": [],
          "extraZeroFloat": 0.5E-2,
          "extraInt": 0,
          "extraNeg": -42.75e+1,
          "extraBool": true,
          "extraFalse": false,
          "extraNull": null,
          "extraArray": [1, "two", [true, false, null], {"nested": 42}],
          "namespace": null,
          "className": null,
          "errors": [
            {},
            123,
            {
              "name": "EscapedDescription",
              "code": "Order<T>&\"Escaped\"",
              "type": "unknown_type_value",
              "severity": "unknown_severity_value",
              "retryability": "unknown_retryability_value",
              "descriptionKey": "err.escaped",
              "parameters": "not-an-array-skipped",
              "description": "Quote:\" Backslash:\\ Slash:\/ Tab:\t Newline:\n CR:\r BS:\b FF:\f NUL:\u0000 NEL:\u0085 LS:\u2028 PS:\u2029"
            },
            {
              "name": "EmptyParamsError",
              "code": "Order.EmptyParams",
              "type": "   ",
              "description": "   ",
              "parameters": []
            },
            {
              "name": "ParameterizedBraces",
              "code": "Order.Param",
              "type": "business",
              "severity": "critical",
              "retryability": "nonretryable",
              "description": "Escaped {{literal}} }} } and {namedToken} and {0:N2} for {1}",
              "parameters": [
                {},
                99,
                { "name": "amount", "type": "decimal", "extraField": { "k": "v" } },
                { "name": "event", "type": null }
              ]
            }
          ]
        }
        """;

        var (diags, generated) = RunGeneratorWithOutput(json);
        Assert.Contains(diags, d => d.Id == "RESULT_DOM_004");
        Assert.DoesNotContain(diags, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Contains("EscapedDescription", generated, StringComparison.Ordinal);
        Assert.Contains("ParameterizedBraces(decimal amount, string @event)", generated, StringComparison.Ordinal);
        Assert.Contains("&lt;T&gt;&amp;", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Parser_DetectsNonArrayErrorsProperty_And_InvalidFormatPlaceholders()
    {
        Assert.False(DomainErrorJsonParser.HasInvalidErrorsProperty("   "));
        Assert.True(DomainErrorJsonParser.HasInvalidErrorsProperty("{\"errors\": 123}"));
        Assert.Null(DomainErrorJsonParser.TryParse("   "));

        // Unclosed `{` and out-of-range `{5}` with parameters trigger RESULT_DOM_001
        string badFormatJson = """
        {
          "className": "FmtErrors",
          "errors": [
            {
              "name": "UnclosedBrace",
              "code": "Fmt.Unclosed",
              "description": "Value {0 and unclosed",
              "parameters": [{ "name": "id", "type": "int" }]
            },
            {
              "name": "OutOfRangeIndex",
              "code": "Fmt.OutOfRange",
              "description": "Value {5}",
              "parameters": [{ "name": "id", "type": "int" }]
            }
          ]
        }
        """;
        var diags = RunGenerator(badFormatJson);
        Assert.Contains(diags, d => d.Id == "RESULT_DOM_001");
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{\"className\":\"X\"} trailing")]
    [InlineData("{\"className\" \"MissingColon\"}")]
    [InlineData("{\"className\": 123}")]
    [InlineData("{\"namespace\": 123}")]
    [InlineData("{\"errors\": [{\"bad\" 1}]}")]
    [InlineData("{\"errors\": [{123: 1}]}")]
    [InlineData("{\"errors\": [{\"name\": 123}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [{123:1}]}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [{\"name\" 1}]}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [{\"name\":123}]}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [{\"name\":\"p\",\"type\":123}]}]}")]
    [InlineData("{\"extra\": tru}")]
    [InlineData("{\"extra\": truX}")]
    [InlineData("{\"extra\": -}")]
    [InlineData("{\"extra\": 01}")]
    [InlineData("{\"extra\": -a}")]
    [InlineData("{\"extra\": 1.}")]
    [InlineData("{\"extra\": 1.2e}")]
    [InlineData("{\"extra\": {\"a\" 1}}")]
    [InlineData("{\"extra\": [1 2]}")]
    [InlineData("{\"errors\": \"unterminated")]
    [InlineData("{\"errors\": [123 456]}")]
    [InlineData("{\"errors\": [\"unterminated]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"code\":123}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"description\":123}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"type\":123}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"severity\":123}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"retryability\":123}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"descriptionKey\":123}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"parameters\":\"unterminated}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"extra\":\"unterminated}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\",\"code\":\"B\" \"bad\":1}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [123 456]}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [\"unterminated]}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [{\"name\":\"p\" \"bad\":1}]}]}")]
    [InlineData("{\"errors\": [{\"name\":\"A\", \"parameters\": [{\"name\":\"p\",\"extra\":\"unterminated}]}]}")]
    [InlineData("{\"extra\": ")]
    [InlineData("{\"className\":\"Unterminated\\")]
    [InlineData("{\"className\":\"Bad\\xEscape\"}")]
    [InlineData("{\"className\":\"Short\\u12\"}")]
    [InlineData("{\"className\":\"X\", \"errors\":[{\"name\":\"A\",\"code\":\"A\\nB\",\"description\":\"M\"}]}")]
    public void Parser_RejectsMalformedAndEdgePayloads_CleanlyWithoutCrash(string json)
    {
        var diags = RunGenerator(json);
        if (json != "{}")
        {
            Assert.NotEmpty(diags);
        }
    }

    [Fact]
    public void Parser_RejectsDeeplyNestedAndOversizedPayloads_WithRESULT_DOM_003()
    {
        var deep = new StringBuilder("{\"extra\":");
        for (int i = 0; i < 40; i++) deep.Append('[');
        deep.Append('1');
        for (int i = 0; i < 40; i++) deep.Append(']');
        deep.Append(",\"className\":\"DeepErrors\",\"errors\":[]}");

        var deepDiags = RunGenerator(deep.ToString());
        Assert.Contains(deepDiags, d => d.Id == "RESULT_DOM_003");

        string oversized = "{\"pad\":\"" + new string('a', 1_050_005) + "\"}";
        var bigDiags = RunGenerator(oversized);
        Assert.Contains(bigDiags, d => d.Id == "RESULT_DOM_003");

        // DomainErrorModel value-equality and default-guard branches
        var p1 = ImmutableArray.Create(new DomainErrorParameterModel("id", "int"));
        var p2 = ImmutableArray.Create(new DomainErrorParameterModel("id", "long"));
        var baseModel = new DomainErrorModel("N", "C", "D", "Validation", "Error", "Transient", "key", p1);
        var defaultModel = new DomainErrorModel(null!, null!, null!, "  ", null, null, null, default);
        Assert.Equal("Failure", defaultModel.Type);
        Assert.Empty(defaultModel.Parameters);
        Assert.False(baseModel.Equals(null));
        Assert.False(baseModel.Equals((object?)"other"));
        Assert.True(baseModel.Equals((object)new DomainErrorModel("N", "C", "D", "Validation", "Error", "Transient", "key", p1)));
        Assert.Equal(baseModel.GetHashCode(), new DomainErrorModel("N", "C", "D", "Validation", "Error", "Transient", "key", p1).GetHashCode());
        Assert.NotEqual(0, defaultModel.GetHashCode());
        Assert.False(baseModel.Equals(new DomainErrorModel("N2", "C", "D", "Validation", "Error", "Transient", "key", p1)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C2", "D", "Validation", "Error", "Transient", "key", p1)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C", "D2", "Validation", "Error", "Transient", "key", p1)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C", "D", "Conflict", "Error", "Transient", "key", p1)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C", "D", "Validation", "Info", "Transient", "key", p1)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C", "D", "Validation", "Error", "Permanent", "key", p1)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C", "D", "Validation", "Error", "Transient", "key2", p1)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C", "D", "Validation", "Error", "Transient", "key", default)));
        Assert.False(baseModel.Equals(new DomainErrorModel("N", "C", "D", "Validation", "Error", "Transient", "key", p2)));
    }
}
