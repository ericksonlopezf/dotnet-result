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

public sealed class DomainErrorsGeneratorBranchKillingTests
{
    private sealed class InMemoryAdditionalText(string path, string content) : AdditionalText
    {
        public override string Path => path;
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content, Encoding.UTF8);
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, string GeneratedCode) RunGenerator(string json, string path = "domain.errors.json")
    {
        var compilation = CSharpCompilation.Create(
            "DomainErrBranchAsm",
            new[] { CSharpSyntaxTree.ParseText("namespace DomainErrBranchAsm { public class Anchor {} }") },
            new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Error).Assembly.Location)
            },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new DomainErrorsGenerator())
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(new InMemoryAdditionalText(path, json)));
        driver = driver.RunGenerators(compilation);
        var result = driver.GetRunResult();
        return (result.Diagnostics, string.Join("\n", result.GeneratedTrees.Select(static t => t.GetText().ToString())));
    }

    [Fact]
    public void Models_GetHashCode_MatchExactPolynomialHashContract()
    {
        var p = new DomainErrorParameterModel("orderId", "System.Guid");
        int expectedParamHash = unchecked((StringComparer.Ordinal.GetHashCode("orderId") * 397) ^ StringComparer.Ordinal.GetHashCode("System.Guid"));
        Assert.Equal(expectedParamHash, p.GetHashCode());

        var err = new DomainErrorModel(
            "NotFound",
            "Order.NotFound",
            "Order '{0}' missing",
            "NotFound",
            "Warning",
            "Permanent",
            "err.order.not_found",
            ImmutableArray.Create(p));

        int expectedErrHash;
        unchecked
        {
            expectedErrHash = StringComparer.Ordinal.GetHashCode("NotFound");
            expectedErrHash = (expectedErrHash * 397) ^ StringComparer.Ordinal.GetHashCode("Order.NotFound");
            expectedErrHash = (expectedErrHash * 397) ^ StringComparer.Ordinal.GetHashCode("Order '{0}' missing");
            expectedErrHash = (expectedErrHash * 397) ^ StringComparer.Ordinal.GetHashCode("NotFound");
            expectedErrHash = (expectedErrHash * 397) ^ StringComparer.Ordinal.GetHashCode("Warning");
            expectedErrHash = (expectedErrHash * 397) ^ StringComparer.Ordinal.GetHashCode("Permanent");
            expectedErrHash = (expectedErrHash * 397) ^ StringComparer.Ordinal.GetHashCode("err.order.not_found");
            expectedErrHash = (expectedErrHash * 397) ^ 1;
        }
        Assert.Equal(expectedErrHash, err.GetHashCode());

        var cls = new DomainErrorClassModel("MyApp.Domain", "OrderErrors", ImmutableArray.Create(err));
        int expectedClsHash;
        unchecked
        {
            expectedClsHash = StringComparer.Ordinal.GetHashCode("MyApp.Domain");
            expectedClsHash = (expectedClsHash * 397) ^ StringComparer.Ordinal.GetHashCode("OrderErrors");
            expectedClsHash = (expectedClsHash * 397) ^ 1;
        }
        Assert.Equal(expectedClsHash, cls.GetHashCode());
    }

    [Fact]
    public void JsonParser_EnforcesMaxLengthBoundary_And_RejectsAllMalformedTokens()
    {
        const string prefix = "{\"errors\":[]";
        int padCount = DomainErrorJsonParser.MaxJsonLength - prefix.Length - 1;
        string exactMax = prefix + new string(' ', padCount) + "}";
        Assert.Equal(DomainErrorJsonParser.MaxJsonLength, exactMax.Length);
        Assert.NotNull(DomainErrorJsonParser.TryParse(exactMax));

        string overMax = prefix + new string(' ', padCount + 1) + "}";
        Assert.Null(DomainErrorJsonParser.TryParse(overMax));

        // Non-object root, EOF, missing colon/comma, bad keys/values, bad escapes & literals
        string[] malformed =
        [
            "[]",
            "\"className\":\"X\"}",
            "{:\"X\"}",
            "{\"namespace\":}",
            "{\"className\":}",
            "{\"errors\":}",
            "{",
            "{1:2}",
            "{\"namespace\" \"A\"}",
            "{\"namespace\":\"A\" \"className\":\"B\"}",
            "{\"namespace\":123}",
            "{\"className\":123}",
            "{\"namespace\":nul",
            "{\"namespace\":nul}",
            "{\"className\":nu}",
            "{\"errors\":tr}",
            "{\"errors\":fa}",
            "{\"errors\":\"unterminated}",
            "{\"extra\": ",
            "{\"namespace\":\"abc\\",
            "{\"namespace\":\"line\nbreak\"}",
            "{\"namespace\":\"bad\\q\"}",
            "{\"namespace\":\"\\u12",
            "{\"namespace\":\"bad\\u12\"}",
            "{\"namespace\":\"bad\\uZZZZ\"}",
            "{\"namespace\":\"\t}",
            "{\"namespace\":\"\\u    }",
            "{\"namespace\":\"\\\t}",
            "{\"errors\":[",
            "{\"errors\":[}",
            "{\"errors\":[{]}",
            "{\"errors\":[123}",
            "{\"errors\":[tr]}",
            "{\"errors\":[{} {}]}",
            "{\"errors\":[{1:2}]}",
            "{\"errors\":[{\"name\" 1}]}",
            "{\"errors\":[{\"name\":1}]}",
            "{\"errors\":[{\"code\":1}]}",
            "{\"errors\":[{\"description\":1}]}",
            "{\"errors\":[{\"type\":1}]}",
            "{\"errors\":[{\"severity\":1}]}",
            "{\"errors\":[{\"retryability\":1}]}",
            "{\"errors\":[{\"descriptionKey\":1}]}",
            "{\"errors\":[{\"parameters\":tr}]}",
            "{\"errors\":[{\"parameters\":[}",
            "{\"errors\":[{\"unknown\":tr}]}",
            "{\"errors\":[{\"name\":\"A\",\"code\":\"B\" \"type\":\"Failure\"}]}",
            "{\"errors\":[{\"name\":\"A\",\"code\":\"B\"]}",
            "{\"errors\":[{\"parameters\":[}]}",
            "{\"errors\":[{\"parameters\":[{}]}",
            "{\"errors\":[{\"parameters\":[{\"name\":}]}",
            "{\"errors\":[{\"parameters\":[{}}]}",
            "{\"errors\":[{\"parameters\":[{\"name\":\"p\"]}]}",
            "{\"errors\":[{\"parameters\":[{\"name\":}]}]}",
            "{\"errors\":[{\"parameters\":[{\"name\" ]}]}" ,
            "{\"errors\":[{\"parameters\":[{\"name\":]}]}" ,
            "{\"errors\":[{\"parameters\":[{\"name\":\"p\",\"type\":]}]}",
            "{\"errors\":[{\"parameters\":[{\"name\":\"p\",\"extra\":]}]}",
            "{\"errors\":[{\"parameters\":[{\"name\":\"p\"]}]}]}",
            "{\"errors\":[{\"parameters\":[{]}]}",
            "{\"errors\":[{\"parameters\":[tr]}]}",
            "{\"errors\":[{\"parameters\":[{} {}]}]}",
            "{\"errors\":[{\"parameters\":[{1:2}]}]}",
            "{\"errors\":[{\"parameters\":[{\"name\" 1}]}]}",
            "{\"errors\":[{\"parameters\":[{\"name\":1}]}]}",
            "{\"errors\":[{\"parameters\":[{\"type\":1}]}]}",
            "{\"errors\":[{\"parameters\":[{\"extra\":tr}]}]}",
            "{\"errors\":[{\"parameters\":[{\"name\":\"p\",\"type\":\"int\" \"x\":1}]}]}",
            "{\"extra\":-",
            "{\"extra\":0",
            "{\"extra\":00}",
            "{\"extra\":09}",
            "{\"extra\":1.",
            "{\"extra\":1.}",
            "{\"extra\":1.a}",
            "{\"extra\":1e",
            "{\"extra\":1e}",
            "{\"extra\":1e+}",
            "{\"extra\":1e-}",
            "{\"extra\":1ea}"
        ];

        foreach (string bad in malformed)
        {
            Assert.Null(DomainErrorJsonParser.TryParse(bad));
        }

        // Valid boundary whitespace, numbers, unicode & \b\f escapes
        string validJson = """
        {
          "extraZero": 0,
          "extraZeroSpace": 0 ,
          "extraZeroFloat": 0.0,
          "extraNineFloat": 0.9,
          "extraExp0": 1e0,
          "extraExp9": 1e9,
          "extraExpPlus": 1E+0,
          "extraExpMinus": 1E-9,
          "errors": [
            { },
            {
              "name": "Unicode\u0041",
              "code": "Code.U",
              "description": "Bell\bForm\f",
              "parameters": [ { } ]
            }
          ]
        }
        """;
        var parsed = DomainErrorJsonParser.TryParse(validJson);
        Assert.NotNull(parsed);
        Assert.Single(parsed!.Errors);
        Assert.Equal("UnicodeA", parsed.Errors[0].Name);
        Assert.Equal("Bell\bForm\f", parsed.Errors[0].Description);
        Assert.NotNull(DomainErrorJsonParser.TryParse("{ }   \n\t"));
        Assert.NotNull(DomainErrorJsonParser.TryParse("{\"className\" :\"Spaced\"}"));
        Assert.NotNull(DomainErrorJsonParser.TryParse("{\"extra\":10}"));
        Assert.NotNull(DomainErrorJsonParser.TryParse("{\"errors\":[{\"name\":\"P\",\"code\":\"C\",\"parameters\":[{\"name\" :\"p\"}]}]}"));
        Assert.NotNull(DomainErrorJsonParser.TryParse("{\"errors\":[   ]}"));
        Assert.NotNull(DomainErrorJsonParser.TryParse("{\"errors\":[{\"parameters\":[   ]}]}"));

        var wsTypeParsed = DomainErrorJsonParser.TryParse("{\"errors\":[{\"name\":\"P\",\"code\":\"C\",\"parameters\":[{\"name\":\"p\",\"type\":\"   \"}]}]}");
        Assert.NotNull(wsTypeParsed);
        Assert.Equal("string", wsTypeParsed!.Errors[0].Parameters[0].Type);
    }

    [Fact]
    public void Generator_EmitsExactDiagnosticsDescriptorsEscapesAndFormatTemplates()
    {
        // RESULT_DOM_001 (invalid identifier, control char in code, out-of-range format, unclosed brace), RESULT_DOM_002, RESULT_DOM_004
        string diagJson = """
        {
          "namespace": "Diag.Ns",
          "className": "DiagErrors",
          "errors": [
            { "name": "123InvalidName", "code": "Valid.Code" },
            { "name": "BadCodeCtrl", "code": "Invalid\tCode" },
            {
              "name": "BadFormatArgCount",
              "code": "Fmt.ArgCount",
              "description": "Value {1}",
              "parameters": [{ "name": "x", "type": "int" }]
            },
            {
              "name": "ValidSpaceInCode",
              "code": "Code With Space",
              "description": "",
              "type": "notfound",
              "severity": "badsev",
              "retryability": "badret"
            },
            {
              "name": "ValidSpaceInCode",
              "code": "Dup.Code",
              "type": "unexpected"
            },
            {
              "name": "FallbackWithParam",
              "code": "Param.Code",
              "description": "",
              "type": "forbidden",
              "retryability": "notapplicable",
              "parameters": [
                { "name": "a", "type": "int" },
                { "name": "b", "type": "string" }
              ]
            },
            {
              "name": "UnavailableErr",
              "code": "Svc.Down",
              "description": "Escaped {{brace}} and {0:N2} and {1} and {token} single } double }}",
              "type": "unavailable",
              "parameters": [
                { "name": "x", "type": "double" },
                { "name": "y", "type": null }
              ]
            },
            {
              "name": "ControlEscapes",
              "code": "Esc.All",
              "description": "a\u0000b\bc\fd\u0085e\u2028f\u2029g",
              "type": "business"
            }
          ]
        }
        """;

        var (diags, code) = RunGenerator(diagJson);

        var dom001 = diags.Where(d => d.Id == "RESULT_DOM_001").ToList();
        Assert.Equal(3, dom001.Count);
        Assert.Contains(dom001, d => d.GetMessage().Contains("123InvalidName", StringComparison.Ordinal));
        Assert.Contains(dom001, d => d.GetMessage().Contains("Invalid\tCode", StringComparison.Ordinal));
        Assert.Contains(dom001, d => d.GetMessage().Contains("BadFormatArgCount (format template)", StringComparison.Ordinal));
        Assert.DoesNotContain("BadFormatArgCount(", code, StringComparison.Ordinal);

        // Standalone format placeholder boundary checks (unclosed brace, escaped {{99}}, trailing {{, colon separator {5:N2}, trailing single })
        var (unclosedDiags, unclosedCode) = RunGenerator("""{ "errors": [ { "name": "OnlyUnclosed", "code": "U.1", "description": "abc {", "parameters": [{ "name": "x", "type": "int" }] } ] }""");
        Assert.Contains(unclosedDiags, d => d.Id == "RESULT_DOM_001");
        Assert.DoesNotContain("OnlyUnclosed(", unclosedCode, StringComparison.Ordinal);

        var (colonBadDiags, _) = RunGenerator("""{ "errors": [ { "name": "ColonOutOfRange", "code": "C.1", "description": "val {5:N2}", "parameters": [{ "name": "x", "type": "int" }] } ] }""");
        Assert.Contains(colonBadDiags, d => d.Id == "RESULT_DOM_001");

        var (escapedValidDiags, escapedValidCode) = RunGenerator("""
        {
          "errors": [
            {
              "name": "EscapedEdges",
              "code": "E.1",
              "description": "} {{99}} {0} {{",
              "parameters": [{ "name": "x", "type": "int" }]
            },
            {
              "name": "EndBrace",
              "code": "E.2",
              "description": "{{0}} {0} }",
              "parameters": [{ "name": "x", "type": "int" }]
            },
            { "name": "T_Timeout", "code": "T.1", "type": "timeout" },
            { "name": "T_Domain", "code": "T.2", "type": "domain" },
            { "name": "T_Infra", "code": "T.3", "type": "infrastructure" },
            { "name": "T_Custom", "code": "T.4", "type": "custom" },
            { "name": "T_Unauth", "code": "T.5", "type": "unauthorized" },
            { "name": "T_Valid", "code": "T.6", "type": "validation" },
            { "name": "T_Conflict", "code": "T.7", "type": "conflict" }
          ]
        }
        """);
        Assert.DoesNotContain(escapedValidDiags, d => d.Id is "RESULT_DOM_001" or "RESULT_DOM_004");
        Assert.Contains("\"}} {{99}} {0} {{\"", escapedValidCode, StringComparison.Ordinal);
        Assert.Contains("\"{{0}} {0} }}\"", escapedValidCode, StringComparison.Ordinal);

        var dom002 = Assert.Single(diags, d => d.Id == "RESULT_DOM_002");
        Assert.Equal("Usage", dom002.Descriptor.Category);
        Assert.EndsWith("#result_dom_002", dom002.Descriptor.HelpLinkUri, StringComparison.Ordinal);

        var dom004 = diags.Where(d => d.Id == "RESULT_DOM_004").ToList();
        Assert.Equal(2, dom004.Count);
        Assert.Equal("Unrecognized domain error classification value", dom004[0].Descriptor.Title.ToString());
        Assert.Equal("Usage", dom004[0].Descriptor.Category);
        Assert.EndsWith("#result_dom_004", dom004[0].Descriptor.HelpLinkUri, StringComparison.Ordinal);
        Assert.Contains(dom004, d => d.GetMessage().Contains("severity 'badsev'", StringComparison.Ordinal));
        Assert.Contains(dom004, d => d.GetMessage().Contains("retryability 'badret'", StringComparison.Ordinal));

        var (_, dom004TypeDiags) = (0, RunGenerator("""{ "errors": [ { "name": "T", "code": "T.1", "type": "mystery" } ] }""").Diagnostics);
        var typeDiag = Assert.Single(dom004TypeDiags, d => d.Id == "RESULT_DOM_004");
        Assert.Contains("type 'mystery'", typeDiag.GetMessage(), StringComparison.Ordinal);

        var (malformedDiags, _) = RunGenerator("{ bad json", "bad.domainerrors.json");
        var dom003 = Assert.Single(malformedDiags, d => d.Id == "RESULT_DOM_003");
        Assert.Equal("Usage", dom003.Descriptor.Category);
        Assert.EndsWith("#result_dom_003", dom003.Descriptor.HelpLinkUri, StringComparison.Ordinal);

        Assert.Contains("Error.Create(\"Code With Space\", \"Code With Space\")", code, StringComparison.Ordinal);
        Assert.Contains("WithType(global::EricksonLopez.Result.ErrorType.NotFound)", code, StringComparison.Ordinal);
        Assert.Contains("Error.Create(\"Param.Code\", global::System.String.Format(global::System.Globalization.CultureInfo.InvariantCulture, \"Param.Code\", a, b))", code, StringComparison.Ordinal);
        Assert.Contains("WithType(global::EricksonLopez.Result.ErrorType.Forbidden)", code, StringComparison.Ordinal);
        Assert.Contains("WithRetryability(global::EricksonLopez.Result.ErrorRetryability.NotApplicable)", code, StringComparison.Ordinal);
        Assert.Contains("\"Escaped {{brace}} and {0:N2} and {1} and {{token}} single }} double }}\"", code, StringComparison.Ordinal);
        Assert.Contains("WithType(global::EricksonLopez.Result.ErrorType.Unavailable)", code, StringComparison.Ordinal);
        Assert.Contains("\"a\\0b\\bc\\fd\\u0085e\\u2028f\\u2029g\"", code, StringComparison.Ordinal);
        Assert.Contains("WithType(global::EricksonLopez.Result.ErrorType.Domain)", code, StringComparison.Ordinal);
    }
}
