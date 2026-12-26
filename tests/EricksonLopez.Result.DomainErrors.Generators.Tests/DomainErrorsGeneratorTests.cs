// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.Linq;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.Result.DomainErrors.Generators.Tests;

public class DomainErrorsGeneratorTests
{
    private static CSharpCompilation CreateRealCompilation(string assemblyName, string? extraSource = null)
    {
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?
            .Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(static p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList() ?? [];

        string resultPath = typeof(EricksonLopez.Result.Error).Assembly.Location;
        if (!trustedAssemblies.Any(r => string.Equals(r.Display, resultPath, StringComparison.OrdinalIgnoreCase)))
        {
            trustedAssemblies.Add(MetadataReference.CreateFromFile(resultPath));
        }

        var trees = string.IsNullOrWhiteSpace(extraSource)
            ? []
            : new[] { CSharpSyntaxTree.ParseText(extraSource) };

        return CSharpCompilation.Create(
            assemblyName,
            syntaxTrees: trees,
            references: trustedAssemblies,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
    [Fact]
    public void Generates_StronglyTyped_Error_Factory_Methods_From_ErrorsJson()
    {
        string json = @"
{
  ""namespace"": ""TestDomain.Errors"",
  ""className"": ""OrderErrors"",
  ""errors"": [
    {
      ""name"": ""NotFound"",
      ""code"": ""Order.NotFound"",
      ""description"": ""Order '{0}' was not found."",
      ""type"": ""NotFound"",
      ""severity"": ""Info"",
      ""retryability"": ""Permanent"",
      ""descriptionKey"": ""order.not_found"",
      ""parameters"": [
        {
          ""name"": ""orderId"",
          ""type"": ""string""
        }
      ]
    },
    {
      ""name"": ""PaymentFailed"",
      ""code"": ""Order.PaymentFailed"",
      ""description"": ""Payment failed for order."",
      ""type"": ""Failure"",
      ""severity"": ""Error"",
      ""retryability"": ""Transient""
    }
  ]
}";

        var compilation = CreateRealCompilation("TestCompilation");
        var generator = new DomainErrorsGenerator();
        var additionalText = new TestAdditionalText("order.errors.json", json);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(additionalText));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        diagnostics.Should().BeEmpty();
        outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Length.Should().Be(1);

        string generatedCode = runResult.GeneratedTrees[0].ToString();
        generatedCode.Should().Contain("public static partial class OrderErrors");
        generatedCode.Should().Contain("public static global::EricksonLopez.Result.Error NotFound(string orderId)");
        generatedCode.Should().Contain("global::EricksonLopez.Result.Error.Create(\"Order.NotFound\"");
        generatedCode.Should().Contain("WithType(global::EricksonLopez.Result.ErrorType.NotFound)");
        generatedCode.Should().Contain("WithSeverity(global::EricksonLopez.Result.ErrorSeverity.Info)");
        generatedCode.Should().Contain("WithRetryability(global::EricksonLopez.Result.ErrorRetryability.Permanent)");
        generatedCode.Should().Contain("WithDescriptionKey(\"order.not_found\")");
        generatedCode.Should().Contain("public static global::EricksonLopez.Result.Error PaymentFailed()");
        generatedCode.Should().Contain("global::EricksonLopez.Result.Error.Create(\"Order.PaymentFailed\"");
        generatedCode.Should().Contain("WithType(global::EricksonLopez.Result.ErrorType.Failure)");
        generatedCode.Should().Contain("WithSeverity(global::EricksonLopez.Result.ErrorSeverity.Error)");
        generatedCode.Should().Contain("WithRetryability(global::EricksonLopez.Result.ErrorRetryability.Transient)");
    }

    [Fact]
    public void Ignores_NonMatching_Files()
    {
        string json = "{ \"test\": 123 }";
        var compilation = CSharpCompilation.Create("TestCompilation");
        var generator = new DomainErrorsGenerator();
        var additionalText = new TestAdditionalText("other.json", json);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(additionalText));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        diagnostics.Should().BeEmpty();
        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Should().BeEmpty();
    }

    [Fact]
    public void Generates_All_ErrorTypes_And_Escapes_Strings()
    {
        string json = @"
{
  ""namespace"": ""EscapedDomain.Errors"",
  ""className"": ""SpecialErrors"",
  ""errors"": [
    {
      ""name"": ""ValidationErr"",
      ""code"": ""Special.ValSlash\\path"",
      ""description"": ""Line 1\r\nLine 2 with \\slash"",
      ""type"": ""Validation"",
      ""severity"": ""Warning""
    },
    {
      ""name"": ""ConflictErr"",
      ""code"": ""Special.Conflict"",
      ""description"": ""Conflict occurred"",
      ""type"": ""Conflict"",
      ""retryability"": ""NonRetryable""
    },
    {
      ""name"": ""UnauthorizedErr"",
      ""code"": ""Special.Unauthorized"",
      ""description"": ""Unauthorized"",
      ""type"": ""Unauthorized""
    },
    {
      ""name"": ""ForbiddenErr"",
      ""code"": ""Special.Forbidden"",
      ""description"": ""Forbidden"",
      ""type"": ""Forbidden""
    },
    {
      ""name"": ""UnavailableErr"",
      ""code"": ""Special.Unavailable"",
      ""description"": ""Unavailable"",
      ""type"": ""Unavailable""
    },
    {
      ""name"": ""UnexpectedErr"",
      ""code"": ""Special.Unexpected"",
      ""description"": ""Unexpected"",
      ""type"": ""Unexpected""
    },
    {
      ""name"": ""CustomUnknownTypeErr"",
      ""code"": ""Special.Custom"",
      ""description"": ""Custom fallback"",
      ""type"": ""UnknownType""
    }
  ]
}";

        var compilation = CreateRealCompilation("TestCompilation");
        var generator = new DomainErrorsGenerator();
        var additionalText = new TestAdditionalText("special.errors.json", json);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(additionalText));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        diagnostics.Should().ContainSingle(d => d.Id == "RESULT_DOM_004");
        outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Length.Should().Be(1);

        string generatedCode = runResult.GeneratedTrees[0].ToString();
        generatedCode.Should().Contain("ErrorType.Validation");
        generatedCode.Should().Contain("ErrorSeverity.Warning");
        generatedCode.Should().Contain("ErrorType.Conflict");
        generatedCode.Should().Contain("ErrorRetryability.Permanent");
        generatedCode.Should().Contain("ErrorType.Unauthorized");
        generatedCode.Should().Contain("ErrorType.Forbidden");
        generatedCode.Should().Contain("ErrorType.Unavailable");
        generatedCode.Should().Contain("ErrorType.Unexpected");
        generatedCode.Should().Contain(@"Special.ValSlash\\path");
        generatedCode.Should().Contain(@"""Line 1\r\nLine 2 with \\slash""");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DomainErrorJsonParser_TryParse_WhenNullOrWhitespace_ReturnsNull(string? json)
    {
        var result = DomainErrorJsonParser.TryParse(json!);
        result.Should().BeNull();
    }

    [Fact]
    public void DomainErrorJsonParser_TryParse_WhenNoErrorsKey_ReturnsEmptyModel()
    {
        var result = DomainErrorJsonParser.TryParse("{\"namespace\": \"App.NS\", \"className\": \"AppErrors\"}");
        result.Should().NotBeNull();
        result!.NamespaceName.Should().Be("App.NS");
        result.ClassName.Should().Be("AppErrors");
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void DomainErrorJsonParser_TryParse_WhenMalformedErrorsArray_ReturnsEmptyModel()
    {
        var result = DomainErrorJsonParser.TryParse("{\"errors\": \"not-array\"}");
        result.Should().NotBeNull();
        result!.NamespaceName.Should().Be("Domain.Errors");
        result.ClassName.Should().Be("DomainErrors");
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void DomainErrorJsonParser_TryParse_WhenErrorMissingNameOrCode_SkipsItem()
    {
        string json = @"
{
  ""errors"": [
    { ""name"": """", ""code"": ""Valid.Code"" },
    { ""name"": ""ValidName"", ""code"": """" },
    { ""name"": ""ValidName"", ""code"": ""Valid.Code"" }
  ]
}";
        var result = DomainErrorJsonParser.TryParse(json);
        result.Should().NotBeNull();
        result!.Errors.Length.Should().Be(1);
        result.Errors[0].Name.Should().Be("ValidName");
        result.Errors[0].Code.Should().Be("Valid.Code");
        result.Errors[0].Description.Should().Be(string.Empty);
    }

    [Fact]
    public void DomainErrorJsonParser_TryParse_Parameters_EdgeCases()
    {
        string json = @"
{
  ""errors"": [
    {
      ""name"": ""ParamTest"",
      ""code"": ""Test.Code"",
      ""parameters"": [
        { ""name"": """", ""type"": ""string"" },
        { ""name"": ""p1"" },
        { ""name"": ""p2"", ""type"": ""int"" }
      ]
    },
    {
      ""name"": ""NoParams"",
      ""code"": ""Test.NoParams"",
      ""parameters"": ""malformed""
    }
  ]
}";
        var result = DomainErrorJsonParser.TryParse(json);
        result.Should().NotBeNull();
        result!.Errors.Length.Should().Be(2);

        var p1Error = result.Errors[0];
        p1Error.Parameters.Length.Should().Be(2);
        p1Error.Parameters[0].Name.Should().Be("p1");
        p1Error.Parameters[0].Type.Should().Be("string");
        p1Error.Parameters[1].Name.Should().Be("p2");
        p1Error.Parameters[1].Type.Should().Be("int");

        var noParamsError = result.Errors[1];
        noParamsError.Parameters.Should().BeEmpty();
    }

    [Fact]
    public void DomainErrorParameterModel_EqualityAndHashCode()
    {
        var p1 = new DomainErrorParameterModel("param1", "string");
        var p2 = new DomainErrorParameterModel("param1", "string");
        var p3 = new DomainErrorParameterModel("param2", "string");
        var p4 = new DomainErrorParameterModel("param1", "int");
        var pDefault = new DomainErrorParameterModel(null!, null!);

        p1.Equals(p2).Should().BeTrue();
        (p1 == p2).Should().BeFalse(); // reference equality
        p1.Equals((object)p2).Should().BeTrue();
        p1.GetHashCode().Should().Be(p2.GetHashCode());

        p1.Equals(p3).Should().BeFalse();
        p1.Equals(p4).Should().BeFalse();
        DomainErrorParameterModel? nullParam = null;
        p1.Equals(nullParam).Should().BeFalse();
        object? nullObj = null;
        p1.Equals(nullObj).Should().BeFalse();
        p1.Equals(new object()).Should().BeFalse();

        pDefault.Name.Should().Be(string.Empty);
        pDefault.Type.Should().Be("string");
    }

    [Fact]
    public void DomainErrorModel_EqualityAndHashCode()
    {
        var paramA = new DomainErrorParameterModel("id", "int");
        var m1 = new DomainErrorModel("Test", "Code.1", "Desc", "Validation", "Warning", "Transient", "key.1", ImmutableArray.Create(paramA));
        var m2 = new DomainErrorModel("Test", "Code.1", "Desc", "Validation", "Warning", "Transient", "key.1", ImmutableArray.Create(paramA));
        var mDifferentCode = new DomainErrorModel("Test", "Code.2", "Desc", "Validation", "Warning", "Transient", "key.1", ImmutableArray.Create(paramA));
        var mDifferentParams = new DomainErrorModel("Test", "Code.1", "Desc", "Validation", "Warning", "Transient", "key.1", ImmutableArray<DomainErrorParameterModel>.Empty);

        var mDiffParamValue = new DomainErrorModel("Test", "Code.1", "Desc", "Validation", "Warning", "Transient", "key.1", ImmutableArray.Create(new DomainErrorParameterModel("other", "int")));

        m1.Equals(m2).Should().BeTrue();
        m1.Equals(m1).Should().BeTrue();
        m1.Equals((object)m2).Should().BeTrue();
        m1.GetHashCode().Should().Be(m2.GetHashCode());

        m1.Equals(mDifferentCode).Should().BeFalse();
        m1.Equals(mDifferentParams).Should().BeFalse();
        m1.Equals(mDiffParamValue).Should().BeFalse();
        DomainErrorModel? nullModel = null;
        m1.Equals(nullModel).Should().BeFalse();
        object? nullObj = null;
        m1.Equals(nullObj).Should().BeFalse();
        m1.Equals(new object()).Should().BeFalse();

        var mNullDefaults = new DomainErrorModel(null!, null!, null!, null, null, null, null, default);
        mNullDefaults.Name.Should().Be(string.Empty);
        mNullDefaults.Code.Should().Be(string.Empty);
        mNullDefaults.Description.Should().Be(string.Empty);
        mNullDefaults.Type.Should().Be("Failure");
        mNullDefaults.Parameters.Should().BeEmpty();
    }

    [Fact]
    public void DomainErrorClassModel_EqualityAndHashCode()
    {
        var err = new DomainErrorModel("E1", "C1", "D1", null, null, null, null, ImmutableArray<DomainErrorParameterModel>.Empty);
        var err2 = new DomainErrorModel("E1", "C2", "D1", null, null, null, null, ImmutableArray<DomainErrorParameterModel>.Empty);
        var c1 = new DomainErrorClassModel("NS", "Class1", ImmutableArray.Create(err));
        var c2 = new DomainErrorClassModel("NS", "Class1", ImmutableArray.Create(err));
        var cDiffNs = new DomainErrorClassModel("DiffNS", "Class1", ImmutableArray.Create(err));
        var cDiffName = new DomainErrorClassModel("NS", "Class2", ImmutableArray.Create(err));
        var cDiffErrors = new DomainErrorClassModel("NS", "Class1", ImmutableArray<DomainErrorModel>.Empty);
        var cDiffErrorItem = new DomainErrorClassModel("NS", "Class1", ImmutableArray.Create(err2));

        c1.Equals(c2).Should().BeTrue();
        c1.Equals(c1).Should().BeTrue();
        c1.Equals((object)c2).Should().BeTrue();
        c1.GetHashCode().Should().Be(c2.GetHashCode());

        c1.Equals(cDiffNs).Should().BeFalse();
        c1.Equals(cDiffName).Should().BeFalse();
        c1.Equals(cDiffErrors).Should().BeFalse();
        c1.Equals(cDiffErrorItem).Should().BeFalse();
        DomainErrorClassModel? nullClass = null;
        c1.Equals(nullClass).Should().BeFalse();
        object? nullObj = null;
        c1.Equals(nullObj).Should().BeFalse();
        c1.Equals(new object()).Should().BeFalse();

        var cDefault = new DomainErrorClassModel(null!, null!, default);
        cDefault.NamespaceName.Should().Be("Domain.Errors");
        cDefault.ClassName.Should().Be("DomainErrors");
        cDefault.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Generates_From_Multiple_DomainErrorsJson_Files_With_Default_ClassName_And_Supports_Domain_Infrastructure_And_ArrayParams()
    {
        string ordersJson = @"
{
  ""namespace"": ""MyApp.Errors"",
  ""errors"": [
    {
      ""name"": ""DomainRuleViolated"",
      ""code"": ""Order.DomainRule"",
      ""description"": ""Domain rule failed for items: {0}"",
      ""type"": ""Domain"",
      ""parameters"": [
        { ""name"": ""items"", ""type"": ""string[]"" }
      ]
    }
  ]
}";

        string usersJson = @"
{
  ""namespace"": ""MyApp.Errors"",
  ""errors"": [
    {
      ""name"": ""DbConnectionFailed"",
      ""code"": ""User.DbFailed"",
      ""description"": ""Infrastructure error on {0}"",
      ""type"": ""Infrastructure"",
      ""parameters"": [
        { ""name"": ""host"", ""type"": ""string"" }
      ]
    }
  ]
}";

        var compilation = CSharpCompilation.Create("MultiFileTestCompilation");
        var generator = new DomainErrorsGenerator();
        var file1 = new TestAdditionalText("orders.domainerrors.json", ordersJson);
        var file2 = new TestAdditionalText("users.domainerrors.json", usersJson);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(file1, file2));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        diagnostics.Should().BeEmpty();
        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Length.Should().Be(2);

        string combined = string.Join("\n", runResult.GeneratedTrees.Select(t => t.ToString()));
        combined.Should().Contain("ErrorType.Domain");
        combined.Should().Contain("ErrorType.Infrastructure");
        combined.Should().Contain("public static global::EricksonLopez.Result.Error DomainRuleViolated(string[] items)");
        combined.Should().Contain("public static global::EricksonLopez.Result.Error DbConnectionFailed(string host)");
    }

    [Fact]
    public void Reports_Diagnostics_For_Invalid_Identifiers_And_Duplicate_Methods()
    {
        string json = @"
{
  ""namespace"": ""MyApp.Errors"",
  ""className"": ""OrderErrors"",
  ""errors"": [
    {
      ""name"": ""123InvalidName"",
      ""code"": ""Order.Invalid1"",
      ""description"": ""Invalid method name""
    },
    {
      ""name"": ""DuplicateErr"",
      ""code"": ""Order.Dup1"",
      ""description"": ""First""
    },
    {
      ""name"": ""DuplicateErr"",
      ""code"": ""Order.Dup2"",
      ""description"": ""Second""
    }
  ]
}";

        var compilation = CSharpCompilation.Create("DiagTestCompilation");
        var generator = new DomainErrorsGenerator();
        var file = new TestAdditionalText("invalid.errors.json", json);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(file));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        var dom001 = diagnostics.Single(d => d.Id == "RESULT_DOM_001");
        dom001.Descriptor.Title.ToString().Should().Be("Invalid C# identifier in domain error configuration");
        dom001.Descriptor.Category.Should().Be("Usage");
        dom001.GetMessage().Should().Be("Domain error declaration in 'invalid.errors.json' contains an invalid C# identifier or type '123InvalidName' and was skipped");

        var dom002 = diagnostics.Single(d => d.Id == "RESULT_DOM_002");
        dom002.Descriptor.Title.ToString().Should().Be("Duplicate domain error factory method in configuration");
        dom002.Descriptor.Category.Should().Be("Usage");
        dom002.GetMessage().Should().Be("Duplicate domain error factory method 'DuplicateErr' in 'invalid.errors.json' was skipped");
    }

    [Fact]
    public void Generates_From_Multiple_Files_With_Same_FileName_In_Different_Directories_And_Deduplicates_CrossFile_Methods()
    {
        string ordersJson = @"
{
  ""namespace"": ""MyApp.Errors"",
  ""className"": ""DomainErrors"",
  ""errors"": [
    {
      ""name"": ""SharedError"",
      ""code"": ""Order.Shared"",
      ""description"": ""Shared error {0}"",
      ""parameters"": [
        { ""name"": ""id"", ""type"": ""string"" }
      ]
    },
    {
      ""name"": ""OrderOnly"",
      ""code"": ""Order.Only"",
      ""description"": ""Order only""
    }
  ]
}";

        string usersJson = @"
{
  ""namespace"": ""MyApp.Errors"",
  ""className"": ""DomainErrors"",
  ""errors"": [
    {
      ""name"": ""SharedError"",
      ""code"": ""User.SharedDuplicate"",
      ""description"": ""Duplicate across files {0}"",
      ""parameters"": [
        { ""name"": ""userId"", ""type"": ""string"" }
      ]
    },
    {
      ""name"": ""UserOnly"",
      ""code"": ""User.Only"",
      ""description"": ""User only""
    }
  ]
}";

        var compilation = CSharpCompilation.Create("SameFileNameMultiDirCompilation");
        var generator = new DomainErrorsGenerator();
        var file1 = new TestAdditionalText("Modules/Orders/domain.domainerrors.json", ordersJson);
        var file2 = new TestAdditionalText("Modules/Users/domain.domainerrors.json", usersJson);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(file1, file2));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        diagnostics.Should().ContainSingle(d => d.Id == "RESULT_DOM_002");
        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Length.Should().Be(2);

        string combined = string.Join("\n", runResult.GeneratedTrees.Select(t => t.ToString()));
        combined.Should().Contain("OrderOnly()");
        combined.Should().Contain("UserOnly()");
        combined.Should().Contain("Order.Shared");
        combined.Should().NotContain("User.SharedDuplicate");
    }

    [Fact]
    public void Reports_Diagnostic_For_Malformed_Json_Configuration()
    {
        var compilation = CSharpCompilation.Create("MalformedJsonCompilation");
        var generator = new DomainErrorsGenerator();
        var malformedFile = new TestAdditionalText("broken.domainerrors.json", "{ invalid json ");
        var nonArrayErrorsFile = new TestAdditionalText("notarray.errors.json", "{\"errors\": \"not-array\"}");

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(malformedFile, nonArrayErrorsFile));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        var dom003 = diagnostics.Where(d => d.Id == "RESULT_DOM_003").ToList();
        dom003.Should().HaveCount(2);
        dom003[0].Descriptor.Title.ToString().Should().Be("Malformed domain error configuration file");
        dom003[0].Descriptor.Category.Should().Be("Usage");
        dom003[0].GetMessage().Should().Be("Domain error configuration file 'broken.domainerrors.json' contains malformed JSON and was skipped");
        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Should().BeEmpty();
    }

    [Fact]
    public void ExactGeneratedSource_And_AllMappings_And_Sanitization_And_ParserEdgeCases_AreVerified()
    {
        // 1. Parser edge cases: escaped quotes, backslashes, brackets/braces inside strings, and malformed JSON structures
        DomainErrorJsonParser.TryParse("{").Should().BeNull();
        DomainErrorJsonParser.TryParse("not-brace}").Should().BeNull();
        DomainErrorJsonParser.TryParse("{not-brace").Should().BeNull();
        DomainErrorJsonParser.TryParse("{}").Should().NotBeNull();
        DomainErrorJsonParser.TryParse("{} {}").Should().BeNull();
        DomainErrorJsonParser.TryParse("{\"a\": ]}").Should().BeNull();
        DomainErrorJsonParser.TryParse("{\"a\": [1}").Should().BeNull();
        DomainErrorJsonParser.TryParse("{\"a\": \"unterminated}").Should().BeNull();
        DomainErrorJsonParser.HasInvalidErrorsProperty("").Should().BeFalse();
        DomainErrorJsonParser.HasInvalidErrorsProperty("{\"namespace\":\"N\"}").Should().BeFalse();
        DomainErrorJsonParser.HasInvalidErrorsProperty("{\"errors\":[]}").Should().BeFalse();
        DomainErrorJsonParser.HasInvalidErrorsProperty("{\"errors\":123}").Should().BeTrue();

        var compactEscaped = DomainErrorJsonParser.TryParse(
            "{\"other\":[1],\"errors\":[{\"name\":\"E1\",\"code\":\"C1\",\"description\":\"Unmatched \\\" ] and } end\",\"parameters\":[{\"name\":\"p1\",\"type\":\"int\"}]}]}");
        compactEscaped.Should().NotBeNull();
        compactEscaped!.Errors.Should().ContainSingle();
        compactEscaped.Errors[0].Parameters.Should().ContainSingle();
        compactEscaped.Errors[0].Parameters[0].Name.Should().Be("p1");
        compactEscaped.Errors[0].Parameters[0].Type.Should().Be("int");

        var escapedJson = @"
{
  ""namespace"": ""My_Domain.Errors"",
  ""className"": ""class"",
  ""errors"": [
    {
      ""name"": ""event"",
      ""code"": ""E.Quote\""Code"",
      ""description"": ""Msg \""{0}\"" and {1} [br] {obj} \\slash"",
      ""type"": ""Timeout"",
      ""severity"": ""Critical"",
      ""retryability"": ""Default"",
      ""descriptionKey"": ""k.1"",
      ""parameters"": [
        { ""name"": ""int"", ""type"": ""int"" },
        { ""name"": ""second"", ""type"": ""string"" }
      ]
    },
    {
      ""name"": ""CustomErr"",
      ""code"": ""E.Custom"",
      ""description"": ""Plain"",
      ""type"": ""Custom"",
      ""severity"": ""UnknownSev"",
      ""retryability"": ""UnknownRet""
    }
  ]
}";
        var version = typeof(DomainErrorsGenerator).Assembly.GetName().Version!.ToString();
        var compilation = CreateRealCompilation("ExactTestCompilation");
        var generator = new DomainErrorsGenerator();

        var emptyFile = new TestAdditionalText("empty.errors.json", "   ");
        var nullTextFile = new NullAdditionalText("null.errors.json");
        var badNsFile = new TestAdditionalText("badns.errors.json", "{\"namespace\":\"MyApp.123Bad\",\"className\":\"BadNsClass\",\"errors\":[]}");
        var badClassFile = new TestAdditionalText("badclass.errors.json", "{\"namespace\":\"MyApp\",\"className\":\"123Bad\",\"errors\":[]}");
        var badParamFile = new TestAdditionalText("badparam.errors.json", @"
{
  ""namespace"": ""MyApp"",
  ""className"": ""ParamErrors"",
  ""errors"": [
    { ""name"": ""BadPName"", ""code"": ""C1"", ""description"": ""D"", ""parameters"": [{ ""name"": ""123p"", ""type"": ""int"" }] },
    { ""name"": ""BadPType1"", ""code"": ""C2"", ""description"": ""D"", ""parameters"": [{ ""name"": ""p"", ""type"": ""(int, string)"" }] },
    { ""name"": ""BadPType2"", ""code"": ""C3"", ""description"": ""D"", ""parameters"": [{ ""name"": ""p"", ""type"": ""int +"" }] },
    { ""name"": ""Overload"", ""code"": ""C4"", ""description"": ""{0}-{1}"", ""parameters"": [{ ""name"": ""a"", ""type"": ""int"" }, { ""name"": ""b"", ""type"": ""string"" }] },
    { ""name"": ""Overload"", ""code"": ""C5"", ""description"": ""{0}-{1}"", ""parameters"": [{ ""name"": ""a"", ""type"": ""int"" }, { ""name"": ""b"", ""type"": ""int"" }] },
    { ""name"": ""Overload"", ""code"": ""C6"", ""description"": ""{0}-{1}"", ""parameters"": [{ ""name"": ""x"", ""type"": ""int"" }, { ""name"": ""y"", ""type"": ""string"" }] }
  ]
}");
        var mainFile = new TestAdditionalText(".errors.json", escapedJson);
        var dupPath1 = new TestAdditionalText("a/b-c_1.errors.json", "{\"namespace\":\"N1\",\"className\":\"C\",\"errors\":[]}");
        var dupPath2 = new TestAdditionalText("b/b-c_1.errors.json", "{\"namespace\":\"N2\",\"className\":\"C\",\"errors\":[]}");
        var dupPath3 = new TestAdditionalText("b_b-c_1.errors.json", "{\"namespace\":\"N3\",\"className\":\"C\",\"errors\":[]}");
        var dupPath4 = new TestAdditionalText("c/b-c_1.errors.json", "{\"namespace\":\"N4\",\"className\":\"C\",\"errors\":[]}");

        // Four files with the SAME baseStem ("same") AND the SAME sanitized pathPrefix ("b_c_d_same_errors_json")
        var collide1 = new TestAdditionalText("b/c/d/same.errors.json", "{\"namespace\":\"N5\",\"className\":\"SameClass\",\"errors\":[]}");
        var collide2 = new TestAdditionalText("b_c/d/same.errors.json", "{\"namespace\":\"N6\",\"className\":\"SameClass\",\"errors\":[]}");
        var collide3 = new TestAdditionalText("b/c_d/same.errors.json", "{\"namespace\":\"N7\",\"className\":\"SameClass\",\"errors\":[]}");
        var collide4 = new TestAdditionalText("b_c_d/same.errors.json", "{\"namespace\":\"N8\",\"className\":\"SameClass\",\"errors\":[]}");
        var collideDomain = new TestAdditionalText("dir/same.domainerrors.json", "{\"namespace\":\"N9\",\"className\":\"SameClass\",\"errors\":[]}");

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(
                emptyFile, nullTextFile, badNsFile, badClassFile, badParamFile,
                mainFile, dupPath1, dupPath2, dupPath3, dupPath4,
                collide1, collide2, collide3, collide4, collideDomain));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        diagnostics.Count(d => d.Id == "RESULT_DOM_001").Should().Be(5);
        diagnostics.Count(d => d.Id == "RESULT_DOM_002").Should().Be(1);
        diagnostics.Count(d => d.Id == "RESULT_DOM_003").Should().Be(0);
        diagnostics.Where(d => d.Id == "RESULT_DOM_001").Select(d => d.GetMessage()).Should().Contain(
            "Domain error declaration in 'badparam.errors.json' contains an invalid C# identifier or type 'int 123p' and was skipped");

        var runResult = driver.GetRunResult();
        var generatedSources = runResult.Results[0].GeneratedSources;
        var hintNames = generatedSources.Select(s => s.HintName).ToList();

        hintNames.Should().NotContain(h => h.Contains("BadNsClass") || h.Contains("123Bad") || h.Contains("empty") || h.Contains("null"));
        hintNames.Should().Contain("b-c_1.C.g.cs");
        hintNames.Should().Contain("b_b-c_1_errors_json.C.g.cs");
        hintNames.Should().Contain("same.SameClass.g.cs");
        hintNames.Should().Contain("b_c_d_same_errors_json.SameClass.g.cs");
        hintNames.Should().Contain("same.SameClass_2.g.cs");
        hintNames.Should().Contain("same.SameClass_3.g.cs");
        hintNames.Should().Contain("dir_same_domainerrors_json.SameClass.g.cs");

        var paramGenerated = generatedSources.Single(s => s.HintName == "badparam.ParamErrors.g.cs").SourceText.ToString();
        paramGenerated.Should().NotContain("BadPName");
        paramGenerated.Should().NotContain("BadPType1");
        paramGenerated.Should().NotContain("BadPType2");
        paramGenerated.Should().Contain("Overload(int a, string b)");
        paramGenerated.Should().Contain("Overload(int a, int b)");
        paramGenerated.Should().NotContain("C6");

        var mainGenerated = generatedSources.Single(s => s.HintName == "class.g.cs");

        var expectedLines = new[]
        {
            "// <auto-generated/>",
            "#nullable enable",
            "",
            "namespace My_Domain.Errors;",
            "",
            "/// <summary>",
            "/// Strongly-typed domain error factory methods for <c>class</c>.",
            "/// </summary>",
            $"[global::System.CodeDom.Compiler.GeneratedCode(\"EricksonLopez.Result.DomainErrors.Generators\", \"{version}\")]",
            "public static partial class @class",
            "{",
            "    /// <summary>",
            "    /// Creates a domain <see cref=\"global::EricksonLopez.Result.Error\"/> for <c>E.Quote\"Code</c>.",
            "    /// </summary>",
            "    /// <param name=\"int\">The <c>int</c> argument interpolated into the error description.</param>",
            "    /// <param name=\"second\">The <c>second</c> argument interpolated into the error description.</param>",
            "    /// <returns>A configured <see cref=\"global::EricksonLopez.Result.Error\"/> instance for <c>E.Quote\"Code</c>.</returns>",
            "    public static global::EricksonLopez.Result.Error @event(int @int, string second)",
            "    {",
            "        var builder = global::EricksonLopez.Result.Error.Create(\"E.Quote\\\"Code\", global::System.String.Format(global::System.Globalization.CultureInfo.InvariantCulture, \"Msg \\\"{0}\\\" and {1} [br] {{obj}} \\\\slash\", @int, second))",
            "            .WithType(global::EricksonLopez.Result.ErrorType.Unavailable);",
            "        builder = builder.WithSeverity(global::EricksonLopez.Result.ErrorSeverity.Critical);",
            "        builder = builder.WithRetryability(global::EricksonLopez.Result.ErrorRetryability.NotApplicable);",
            "        builder = builder.WithDescriptionKey(\"k.1\");",
            "        return builder.Build();",
            "    }",
            "",
            "    /// <summary>",
            "    /// Creates a domain <see cref=\"global::EricksonLopez.Result.Error\"/> for <c>E.Custom</c>.",
            "    /// </summary>",
            "    /// <returns>A configured <see cref=\"global::EricksonLopez.Result.Error\"/> instance for <c>E.Custom</c>.</returns>",
            "    public static global::EricksonLopez.Result.Error CustomErr()",
            "    {",
            "        var builder = global::EricksonLopez.Result.Error.Create(\"E.Custom\", \"Plain\")",
            "            .WithType(global::EricksonLopez.Result.ErrorType.Custom);",
            "        return builder.Build();",
            "    }",
            "",
            "}",
            ""
        };

        mainGenerated.SourceText.ToString().Replace("\r\n", "\n").Should().Be(string.Join("\n", expectedLines));
    }

    [Fact]
    public void DomainErrorJsonParser_DelimiterAndInitialEscapeState_KillsMutants71_73_82_148_182()
    {
        // Kills Mutants 71 & 73: non-'{' prefix ending with '}' and balanced inner braces must return null
        DomainErrorJsonParser.TryParse("prefix{\"errors\":[]}").Should().BeNull();
        DomainErrorJsonParser.TryParse("[1, 2, 3]").Should().BeNull();
        DomainErrorJsonParser.TryParse("{ \"invalid\": 1 ]").Should().BeNull();

        // Kills Mutant 82: empty first key followed by '{' inside string value breaks brace balance if escaped starts true
        var m82 = DomainErrorJsonParser.TryParse("{\"\":\"{\",\"errors\":[{\"name\":\"E1\",\"code\":\"C1\"}]}");
        m82.Should().NotBeNull();
        m82!.Errors.Should().ContainSingle(e => e.Name == "E1");

        // Kills Mutant 148: empty string element followed by ']' inside string element breaks FindMatchingBracket if escaped starts true
        var m148 = DomainErrorJsonParser.TryParse("{\"errors\":[\"\",\"]\",{\"name\":\"AfterBracket\",\"code\":\"C2\"}]}");
        m148.Should().NotBeNull();
        m148!.Errors.Should().ContainSingle(e => e.Name == "AfterBracket");

        // Kills Mutant 182: empty string element followed by '{' inside string element breaks SplitJsonObjects if escaped starts true
        var m182 = DomainErrorJsonParser.TryParse("{\"errors\":[\"\",\"{\",{\"name\":\"AfterBrace\",\"code\":\"C3\"}]}");
        m182.Should().NotBeNull();
        m182!.Errors.Should().ContainSingle(e => e.Name == "AfterBrace");
    }

    [Fact]
    public void DomainErrorsGenerator_NamespaceIsolation_HintPrefix_InvalidNameSkip_OverloadDelimiter_And_LiteralCrLf_KillsMutants403_433_487_503_626_628()
    {
        // Kills Mutant 433: GetSafeHintPrefix on non-.errors/.domainerrors stem must not slice negative length
        DomainErrorsGenerator.GetSafeHintPrefix("orders.json").Should().Be("orders");
        DomainErrorsGenerator.GetSafeHintPrefix("orders.errors.json").Should().Be("orders");
        DomainErrorsGenerator.GetSafeHintPrefix("orders.domainerrors.json").Should().Be("orders");

        // Kills Mutant 403: two distinct namespaces with same className and method name must not collide
        var nsFileA = new TestAdditionalText("ServiceA.domainerrors.json", """
        {
          "namespace": "Company.ServiceA",
          "className": "Errors",
          "errors": [
            { "name": "NotFound", "code": "A.NotFound", "type": "NotFound", "description": "A missing" }
          ]
        }
        """);

        var nsFileB = new TestAdditionalText("ServiceB.domainerrors.json", """
        {
          "namespace": "Company.ServiceB",
          "className": "Errors",
          "errors": [
            { "name": "NotFound", "code": "B.NotFound", "type": "NotFound", "description": "B missing" }
          ]
        }
        """);

        // Kills Mutant 503: parameter type signatures ("int", "string") vs ("intstring") / ("A", "BC") vs ("AB", "C") must remain distinct
        var overloadFile = new TestAdditionalText("Collisions.domainerrors.json", """
        {
          "namespace": "Company.App",
          "className": "Collisions",
          "errors": [
            { "name": "Process", "code": "P.1", "description": "{0}-{1}", "parameters": [{"name":"a","type":"A"},{"name":"b","type":"BC"}] },
            { "name": "Process", "code": "P.2", "description": "{0}-{1}", "parameters": [{"name":"a","type":"AB"},{"name":"b","type":"C"}] }
          ]
        }
        """);

        // Kills Mutants 487, 498, 626, 628: invalid error name must be omitted, multiple invalid parameters must emit a single diagnostic (break;), and literal CR/LF characters must be escaped to \r and \n
        string multilineAndInvalidJson =
            "{\"namespace\":\"Company.App\",\"className\":\"MultilineErrors\",\"errors\":[" +
            "{\"name\":\"123SkippedMethod\",\"code\":\"Skip.1\",\"description\":\"Should not emit\"}," +
            "{\"name\":\"TwoInvalidParams\",\"code\":\"Skip.2\",\"description\":\"{0} {1}\",\"parameters\":[{\"name\":\"1bad\",\"type\":\"int\"},{\"name\":\"2bad\",\"type\":\"string\"}]}," +
            "{\"name\":\"Multiline\",\"code\":\"M.1\",\"type\":\"Validation\",\"description\":\"Line 1\\r\\nLine 2\"}" +
            "]}";
        var multilineFile = new TestAdditionalText("Multiline.domainerrors.json", multilineAndInvalidJson);

        var compilation = CSharpCompilation.Create("MutantKillCompilation");
        var generator = new DomainErrorsGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(nsFileA, nsFileB, overloadFile, multilineFile));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);

        diagnostics.Where(d => d.Id == "RESULT_DOM_001").Should().HaveCount(2);
        diagnostics.Where(d => d.Id == "RESULT_DOM_002").Should().BeEmpty();
        diagnostics.Where(d => d.Id == "RESULT_DOM_003").Should().BeEmpty();

        var runResult = driver.GetRunResult();
        runResult.GeneratedTrees.Length.Should().Be(4);

        string allGenerated = string.Join("\n", runResult.GeneratedTrees.Select(t => t.ToString()));
        allGenerated.Should().Contain("namespace Company.ServiceA;");
        allGenerated.Should().Contain("namespace Company.ServiceB;");
        allGenerated.Should().Contain("Process(A a, BC b)");
        allGenerated.Should().Contain("Process(AB a, C b)");
        allGenerated.Should().NotContain("123SkippedMethod");
        allGenerated.Should().NotContain("Skip.1");
        allGenerated.Should().NotContain("TwoInvalidParams");
        allGenerated.Should().Contain("\"Line 1\\r\\nLine 2\"");
    }

    [Fact]
    public void SecurityAndParserAdversarial_PreventsXmlCommentCodeInjection_NestedParameterHijacking_And_BracketCrash()
    {
        // RESULT-GEN-001: XML comment newline + C# injection attempt inside error.Code & XML entities
        string injectionJson = """
        {
          "namespace": "Company.event.Errors",
          "className": "SecurityErrors",
          "errors": [
            {
              "name": "RejectedNewlineCodeInjection",
              "code": "ERR.1</c>\n    public static void InjectedPwn() { }\n    /// <c>",
              "description": "Attempted code injection"
            },
            {
              "name": "SafeXmlEntities",
              "code": "ERR.Xml<tag>&amp;",
              "description": "Unicode \u0041\u0042 and tab\tand slash\/ok",
              "type": "Business",
              "retryability": "NotApplicable"
            },
            {
              "name": "ParametersBeforeName",
              "parameters": [
                { "type": "System.Guid", "name": "orderId" }
              ],
              "code": "ERR.Order",
              "description": "Order {0} failed"
            },
            {
              "name": "BadFormatIndex",
              "code": "ERR.BadFmt",
              "description": "Missing arg {2}",
              "parameters": [
                { "name": "onlyOne", "type": "int" }
              ]
            }
          ]
        }
        """;

        // RESULT-GEN-002: '[' inside string before "errors" and raw control char rejection
        DomainErrorJsonParser.TryParse("{\"note\":\"[bracket before errors\"}").Should().NotBeNull();
        DomainErrorJsonParser.TryParse("{\"note\":\"raw\nnewline\"}").Should().BeNull();
        DomainErrorJsonParser.TryParse(new string(' ', DomainErrorJsonParser.MaxJsonLength + 1)).Should().BeNull();

        var compilation = CreateRealCompilation("AdversarialGenCompilation");
        var generator = new DomainErrorsGenerator();
        var file = new TestAdditionalText("security.errors.json", injectionJson);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(file));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        // RejectedNewlineCodeInjection and BadFormatIndex emit RESULT_DOM_001; output compilation has ZERO C# errors and ZERO injected methods!
        var dom001s = diagnostics.Where(d => d.Id == "RESULT_DOM_001").ToList();
        dom001s.Should().HaveCount(2);
        dom001s[0].Descriptor.HelpLinkUri.Should().EndWith("#result_dom_001");

        outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        var generatedType = outputCompilation.GetTypeByMetadataName("Company.event.Errors.SecurityErrors");
        generatedType.Should().NotBeNull();
        generatedType!.GetMembers("InjectedPwn").Should().BeEmpty();

        string generated = driver.GetRunResult().GeneratedTrees.Single().ToString();
        generated.Should().Contain("namespace Company.@event.Errors;");
        generated.Should().NotContain("InjectedPwn");
        generated.Should().Contain("<c>ERR.Xml&lt;tag&gt;&amp;amp;</c>");
        generated.Should().Contain("ParametersBeforeName(System.Guid orderId)");
        generated.Should().Contain("Unicode AB and tab\\tand slash/ok");
    }

    [Fact]
    public void IncrementalPipeline_CachesOutput_When_UnrelatedSyntaxTree_Changes_And_WarnsOnUnknownSeverityRetryability()
    {
        var errorsJson = new TestAdditionalText("orders.errors.json", """
        {
          "namespace": "CachedDomain",
          "className": "OrderErrors",
          "errors": [
            {
              "name": "Missing",
              "code": "Order.Missing",
              "description": "Order missing",
              "type": "NotFound",
              "severity": "UnknownSev",
              "retryability": "UnknownRetry"
            }
          ]
        }
        """);

        var tree1 = CSharpSyntaxTree.ParseText("namespace App { public class Helper { public int X => 1; } }");
        var tree2 = CSharpSyntaxTree.ParseText("namespace App { public class Helper { public int X => 2; } }");

        var compilation1 = CreateRealCompilation("DomIncTest").AddSyntaxTrees(tree1);
        var generator = new DomainErrorsGenerator().AsSourceGenerator();

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator },
            additionalTexts: new AdditionalText[] { errorsJson },
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(compilation1);
        var firstDiags = driver.GetRunResult().Diagnostics;
        firstDiags.Where(d => d.Id == "RESULT_DOM_004").Should().HaveCount(2);

        var compilation2 = compilation1.ReplaceSyntaxTree(tree1, tree2);
        driver = driver.RunGenerators(compilation2);

        var result2 = driver.GetRunResult().Results[0];
        foreach (var (_, steps) in result2.TrackedOutputSteps)
        {
            foreach (var step in steps)
            {
                foreach (var output in step.Outputs)
                {
                    output.Reason.Should().Be(IncrementalStepRunReason.Cached);
                }
            }
        }
    }

    private sealed class NullAdditionalText(string path) : AdditionalText
    {
        public override string Path => path;
        public override Microsoft.CodeAnalysis.Text.SourceText? GetText(System.Threading.CancellationToken cancellationToken = default) => null;
    }
}
