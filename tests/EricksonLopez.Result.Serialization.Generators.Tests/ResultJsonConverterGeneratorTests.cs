// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace EricksonLopez.Result.Serialization.Generators.Tests;

public class ResultJsonConverterGeneratorTests
{
    [Fact]
    public void Ignores_NonPartial_Classes()
    {
        var source = @"
using System.Text.Json.Serialization;
using EricksonLopez.Result;

[JsonSerializable(typeof(Result<int>))]
public class NonPartialContext : JsonSerializerContext
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().BeEmpty();
        sources.Should().BeEmpty();
    }

    [Fact]
    public void Ignores_Classes_NotInheriting_JsonSerializerContext()
    {
        var source = @"
[JsonSerializable(typeof(Result<int>))]
public partial class OtherClass
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().BeEmpty();
        sources.Should().BeEmpty();
    }

    [Fact]
    public void Emits_Warning_RESULT_GEN_001_For_NonGeneric_Result()
    {
        var source = @"
namespace MyApp;

[JsonSerializable(typeof(Result))]
public partial class AppJsonContext : JsonSerializerContext
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().HaveCount(1);
        diagnostics[0].Id.Should().Be("RESULT_GEN_001");
        diagnostics[0].Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostics[0].Location.Should().NotBe(Location.None);
        diagnostics[0].Descriptor.Title.ToString().Should().Be("[JsonSerializable(typeof(Result))] has no effect for converter generation");
        diagnostics[0].Descriptor.Category.Should().Be("Usage");
        diagnostics[0].Descriptor.HelpLinkUri.Should().Be("https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md#result_gen_001");
        diagnostics[0].Descriptor.Description.ToString().Should().Be(
            "The source generator only generates ResultOfTJsonConverter<T> registrations for Result<T> types. " +
            "Non-generic Result is handled by ResultJsonConverter which is always registered by AddResultConverters(). " +
            "Add [JsonSerializable(typeof(Result<YourDto>))] to register the typed converter for Result<YourDto>.");
        diagnostics[0].GetMessage().Should().Be(
            "[JsonSerializable(typeof(Result))] on 'AppJsonContext' does not generate a ResultJsonConverter. " +
            "Use [JsonSerializable(typeof(Result<YourType>))] to generate a ResultOfTJsonConverter<YourType>. " +
            "The non-generic ResultJsonConverter is added automatically by AddResultConverters() and does not require [JsonSerializable].");
        sources.Should().BeEmpty();
    }

    [Fact]
    public void Emits_Extension_For_Valid_ResultOfT_In_Namespace()
    {
        var source = @"
namespace MyNamespace;

public class UserDto { public int Id { get; set; } }

[JsonSerializable(typeof(Result<UserDto>))]
public partial class AppContext : JsonSerializerContext
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().BeEmpty();
        sources.Should().HaveCount(1);
        sources[0].HintName.Should().Be("AppContextResultConverters.g.cs");

        var text = sources[0].SourceText.ToString();
        text.Should().Contain("namespace MyNamespace;");
        text.Should().Contain("public static class AppContextResultExtensions");
        text.Should().Contain("public static System.Text.Json.JsonSerializerOptions AddResultConverters(this System.Text.Json.JsonSerializerOptions options)");
        text.Should().Contain("public static System.Text.Json.JsonSerializerOptions AddAppContextResultConverters(this System.Text.Json.JsonSerializerOptions options)");
        text.Should().Contain("context.GetTypeInfo(typeof(global::MyNamespace.UserDto))");
    }

    [Fact]
    public void Emits_Extension_For_GlobalNamespace_Context()
    {
        var source = @"
public class GlobalDto { }

[JsonSerializable(typeof(Result<GlobalDto>))]
public partial class GlobalContext : JsonSerializerContext
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().BeEmpty();
        sources.Should().HaveCount(1);
        sources[0].HintName.Should().Be("GlobalContextResultConverters.g.cs");

        var text = sources[0].SourceText.ToString();
        text.Should().NotContain("namespace ");
        text.Should().Contain("public static class GlobalContextResultExtensions");
        text.Should().Contain("context.GetTypeInfo(typeof(global::GlobalDto))");
    }

    [Fact]
    public void Handles_Complex_Generic_Array_CustomTypeInfoPropertyName_Nested_And_Internal_Contexts()
    {
        var source = @"
using System.Collections.Generic;

namespace MyComplexApp;

public class Item { }

public partial class Outer
{
    [JsonSerializable(typeof(Item), TypeInfoPropertyName = ""CustomItemProp"")]
    [JsonSerializable(typeof(Result<Item>))]
    [JsonSerializable(typeof(Result<List<Item>>))]
    [JsonSerializable(typeof(Result<Item[,]>))]
    [JsonSerializable(typeof(Result<Dictionary<string, int>>))]
    [JsonSerializable(typeof(Result<int?>))]
    internal partial class ComplexContext : JsonSerializerContext
    {
    }
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().BeEmpty();
        sources.Should().HaveCount(1);
        sources[0].HintName.Should().Be("Outer_ComplexContextResultConverters.g.cs");

        var text = sources[0].SourceText.ToString();
        text.Should().Contain("internal static class Outer_ComplexContextResultExtensions");
        text.Should().Contain("AddOuter_ComplexContextResultConverters");
        text.Should().Contain("context.CustomItemProp");
        text.Should().Contain("typeof(global::System.Collections.Generic.List<global::MyComplexApp.Item>)");
        text.Should().Contain("typeof(global::MyComplexApp.Item[,])");
        text.Should().Contain("typeof(global::System.Collections.Generic.Dictionary<string, int>)");
        text.Should().Contain("typeof(int?)");
    }

    [Fact]
    public void Compiles_Cleanly_With_Real_SystemTextJsonSourceGenerator_On_V1_V2_Namespace_Collisions_And_Multiple_Contexts()
    {
        var stjGenDll = FindSystemTextJsonSourceGeneratorDll();
        stjGenDll.Should().NotBeNull("System.Text.Json.SourceGeneration.dll must exist in .NET SDK packs");

        var stjAssembly = Assembly.LoadFrom(stjGenDll!);
        var stjGeneratorType = stjAssembly.GetType("System.Text.Json.SourceGeneration.JsonSourceGenerator", throwOnError: true)!;
        var stjGenerator = ((IIncrementalGenerator)Activator.CreateInstance(stjGeneratorType)!).AsSourceGenerator();
        var resultGenerator = new ResultJsonConverterGenerator().AsSourceGenerator();

        var source = @"
using System.Text.Json;
using System.Text.Json.Serialization;
using EricksonLopez.Result;

namespace Api.V1 { public sealed class OrderDto { public int Id { get; set; } } }
namespace Api.V2 { public sealed class OrderDto { public string Code { get; set; } = """"; } }

namespace Api.Serialization
{
    [JsonSerializable(typeof(Result<Api.V1.OrderDto>), TypeInfoPropertyName = ""ResultV1OrderDto"")]
    [JsonSerializable(typeof(Api.V1.OrderDto), TypeInfoPropertyName = ""V1OrderDto"")]
    [JsonSerializable(typeof(Result<Api.V2.OrderDto>), TypeInfoPropertyName = ""ResultV2OrderDto"")]
    [JsonSerializable(typeof(Api.V2.OrderDto), TypeInfoPropertyName = ""V2OrderDto"")]
    public partial class OrderV1V2JsonContext : JsonSerializerContext
    {
    }

    [JsonSerializable(typeof(Api.V1.OrderDto), TypeInfoPropertyName = ""ExplicitV1Dto"")]
    [JsonSerializable(typeof(Result<Api.V1.OrderDto>))]
    public partial class SecondaryJsonContext : JsonSerializerContext
    {
    }

    public static class RegistrationSmoke
    {
        public static JsonSerializerOptions ConfigureBoth()
        {
            var opts = new JsonSerializerOptions();
            opts.AddOrderV1V2JsonContextResultConverters();
            opts.AddSecondaryJsonContextResultConverters();
            return opts;
        }
    }
}
";
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))!
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(static p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList();

        foreach (var extra in new[]
        {
            typeof(EricksonLopez.Result.Result).Assembly.Location,
            typeof(EricksonLopez.Result.Serialization.ResultJsonConverter).Assembly.Location
        })
        {
            if (!trustedAssemblies.Any(r => string.Equals(r.Display, extra, StringComparison.OrdinalIgnoreCase)))
            {
                trustedAssemblies.Add(MetadataReference.CreateFromFile(extra));
            }
        }

        var compilation = CSharpCompilation.Create(
            "StjInteropCompilation",
            new[] { CSharpSyntaxTree.ParseText(source) },
            trustedAssemblies,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(stjGenerator, resultGenerator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var genDiagnostics);

        genDiagnostics.Should().BeEmpty();
        var compilerErrors = outputCompilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToList();
        compilerErrors.Should().BeEmpty();

        using var peStream = new MemoryStream();
        var emitResult = outputCompilation.Emit(peStream);
        emitResult.Success.Should().BeTrue();

        peStream.Position = 0;
        var compiledAsm = Assembly.Load(peStream.ToArray());
        var smokeMethod = compiledAsm.GetType("Api.Serialization.RegistrationSmoke")!.GetMethod("ConfigureBoth")!;
        var configuredOptions = (System.Text.Json.JsonSerializerOptions)smokeMethod.Invoke(null, null)!;
        configuredOptions.Converters.Should().NotBeEmpty();

        var v1DtoType = compiledAsm.GetType("Api.V1.OrderDto")!;
        var v1Dto = Activator.CreateInstance(v1DtoType)!;
        v1DtoType.GetProperty("Id")!.SetValue(v1Dto, 77);
        var resultOfV1Type = typeof(EricksonLopez.Result.Result<>).MakeGenericType(v1DtoType);
        var okV1 = typeof(EricksonLopez.Result.Result)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m => m.Name == "Success" && m.IsGenericMethodDefinition)
            .MakeGenericMethod(v1DtoType)
            .Invoke(null, new[] { v1Dto })!;

        var ctxType = compiledAsm.GetType("Api.Serialization.OrderV1V2JsonContext")!;
        var ctxInstance = (System.Text.Json.Serialization.JsonSerializerContext)Activator.CreateInstance(ctxType, configuredOptions)!;
        var json = System.Text.Json.JsonSerializer.Serialize(okV1, ctxInstance.GetTypeInfo(resultOfV1Type)!);
        json.Should().Contain("\"isSuccess\":true").And.Contain("77");
    }

    [Fact]
    public void Ignores_NonResult_Standard_Types_And_Foreign_Result_Types()
    {
        var source = @"
namespace OtherNs { public class Result<T> { } }

namespace MyApp;

public class ValidDto { }

[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(OtherNs.Result<int>))]
[JsonSerializable(typeof(EricksonLopez.Result.Error))]
[JsonSerializable(typeof(Result<ValidDto>))]
public partial class MixedTypesContext : JsonSerializerContext
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().BeEmpty();
        sources.Should().HaveCount(1);

        var text = sources[0].SourceText.ToString();
        text.Should().Contain("ResultOfTJsonConverter<global::MyApp.ValidDto>");
        text.Should().NotContain("ResultOfTJsonConverter<global::OtherNs.Result");
        text.Should().NotContain("ResultOfTJsonConverter<global::System.String");
        text.Should().NotContain("ResultOfTJsonConverter<global::EricksonLopez.Result.Error>");
    }

    [Fact]
    public void Ignores_Unrelated_Attributes_And_Handles_Combined_Collision_With_NonGeneric_Result()
    {
        var source = @"
namespace NsA { public class Dto { } }
namespace NsB { public class Dto { } }

namespace MyApp;

[System.ComponentModel.Description(""Test"")]
[Serializable]
[JsonSerializable(typeof(Result))]
[JsonSerializable(typeof(Result<NsA.Dto>))]
[JsonSerializable(typeof(Result<NsB.Dto>))]
public partial class MixedContext : JsonSerializerContext
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().HaveCount(1);
        diagnostics[0].Id.Should().Be("RESULT_GEN_001");
        sources.Should().HaveCount(1);

        var text = sources[0].SourceText.ToString();
        text.Should().Contain("typeof(global::NsA.Dto)");
        text.Should().Contain("typeof(global::NsB.Dto)");
    }

    [Fact]
    public void ResultTypeInfo_Equality_And_Operators()
    {
        var t1 = new ResultTypeInfo("global::Foo", "Foo");
        var t2 = new ResultTypeInfo("global::Foo", "Foo");
        var t3 = new ResultTypeInfo("global::Bar", "Bar");
        var t4 = new ResultTypeInfo("global::Foo", "Bar");
        var t5 = new ResultTypeInfo("global::Bar", "Foo");

        t1.Equals(t2).Should().BeTrue();
        t1.Equals((object)t2).Should().BeTrue();
        t1.Equals(t3).Should().BeFalse();
        t1.Equals((object)t3).Should().BeFalse();
        t1.Equals(t4).Should().BeFalse();
        t1.Equals(t5).Should().BeFalse();
        t1.Equals((object?)null).Should().BeFalse();
        t1.Equals(new object()).Should().BeFalse();

        (t1 == t2).Should().BeTrue();
        (t1 != t3).Should().BeTrue();
        (t1 == t3).Should().BeFalse();
        (t1 != t2).Should().BeFalse();

        t1.GetHashCode().Should().Be(t2.GetHashCode());
    }

    [Fact]
    public void ContextInfo_Equality_Includes_FullyQualifiedClassName_ExtensionPrefix_And_Accessibility()
    {
        var t1 = new ResultTypeInfo("global::Foo", string.Empty);
        var t2 = new ResultTypeInfo("global::Bar", string.Empty);

        var c1 = new ContextInfo("C", "OuterA_C", "global::Ns.OuterA.C", "Ns", true, ImmutableArray.Create(t1));
        var c2 = new ContextInfo("C", "OuterA_C", "global::Ns.OuterA.C", "Ns", true, ImmutableArray.Create(t1));
        var cOuterDiff = new ContextInfo("C", "OuterB_C", "global::Ns.OuterB.C", "Ns", true, ImmutableArray.Create(t1));
        var cAccessDiff = new ContextInfo("C", "OuterA_C", "global::Ns.OuterA.C", "Ns", false, ImmutableArray.Create(t1));
        var cNsDiff = new ContextInfo("C", "OuterA_C", "global::OtherNs.OuterA.C", "OtherNs", true, ImmutableArray.Create(t1));
        var cTypesLenDiff = new ContextInfo("C", "OuterA_C", "global::Ns.OuterA.C", "Ns", true, ImmutableArray.Create(t1, t2));
        var cTypesElemDiff = new ContextInfo("C", "OuterA_C", "global::Ns.OuterA.C", "Ns", true, ImmutableArray.Create(t2));
        var cGlobalNs = new ContextInfo("C", "C", "global::C", null, true, ImmutableArray.Create(t1));

        c1.Equals(c2).Should().BeTrue();
        c1.Equals(cOuterDiff).Should().BeFalse();
        c1.Equals(cAccessDiff).Should().BeFalse();
        c1.Equals(cNsDiff).Should().BeFalse();
        c1.Equals(cTypesLenDiff).Should().BeFalse();
        c1.Equals(cTypesElemDiff).Should().BeFalse();
        c1.Equals(cGlobalNs).Should().BeFalse();

        c1.GetHashCode().Should().Be(c2.GetHashCode());
        c1.GetHashCode().Should().NotBe(cOuterDiff.GetHashCode());
        c1.GetHashCode().Should().NotBe(cAccessDiff.GetHashCode());
    }

    [Fact]
    public void Handles_Indirect_Inheritance_EmptyArgs_NonResult_NoAttrs_And_CustomAttrs()
    {
        var indirect = @"
public class BaseContext : JsonSerializerContext { }
public class MyDto { }
[JsonSerializable(typeof(Result<MyDto>))]
public partial class DerivedContext : BaseContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(indirect).Sources.Should().HaveCount(1);

        var emptyArg = @"
public class MyDto { }
[JsonSerializable]
[JsonSerializable(typeof(Result<MyDto>))]
public partial class EmptyArgContext : JsonSerializerContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(emptyArg).Sources.Should().HaveCount(1);

        var onlyNonResult = @"
[JsonSerializable(typeof(int))]
public partial class OnlyNonResultContext : JsonSerializerContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(onlyNonResult).Sources.Should().BeEmpty();

        var noAttrs = "public partial class NoAttrsContext : JsonSerializerContext { }";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(noAttrs).Sources.Should().BeEmpty();

        var customAttr = @"
[AttributeUsage(AttributeTargets.Class)]
public class MyCustomAttribute : Attribute { public MyCustomAttribute(Type t) { } }
[MyCustom(typeof(Result<int>))]
public partial class CustomAttrContext : JsonSerializerContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(customAttr).Sources.Should().BeEmpty();
    }

    [Fact]
    public void IncrementalPipeline_CachesOutput_When_UnrelatedSyntaxTree_Changes()
    {
        var contextTree = CSharpSyntaxTree.ParseText(@"
using System.Text.Json.Serialization;
using EricksonLopez.Result;

namespace MyApp;

public class OrderDto { public int Id { get; set; } }

[JsonSerializable(typeof(Result<OrderDto>))]
public partial class AppJsonContext : JsonSerializerContext
{
}
");
        var unrelatedTree1 = CSharpSyntaxTree.ParseText("namespace MyApp { public class Helper { public int X => 1; } }");
        var unrelatedTree2 = CSharpSyntaxTree.ParseText("namespace MyApp { public class Helper { public int X => 2; } }");

        var references = new MetadataReference[]
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(System.Text.Json.Serialization.JsonSerializerContext).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(EricksonLopez.Result.Result).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(EricksonLopez.Result.Serialization.ResultJsonConverter).Assembly.Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location)
        };

        var compilation1 = CSharpCompilation.Create(
            "IncrementalTest",
            new[] { contextTree, unrelatedTree1 },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new ResultJsonConverterGenerator().AsSourceGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator },
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(compilation1);
        var compilation2 = compilation1.ReplaceSyntaxTree(unrelatedTree1, unrelatedTree2);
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

    [Fact]
    public void Deduplicates_Duplicate_Attributes_Disambiguates_HintNames_And_Respects_Pragmas()
    {
        var dupAttr = @"
namespace MyApp;
public class OrderDto { public int Id { get; set; } }
[JsonSerializable(typeof(Result<OrderDto>))]
[JsonSerializable(typeof(Result<OrderDto>))]
public partial class DuplicateAttrContext : JsonSerializerContext { }
";
        var (dupSources, dupDiags) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(dupAttr);
        dupDiags.Should().BeEmpty();
        dupSources.Should().HaveCount(1);

        var sameNameDiffNs = @"
namespace ModuleA
{
    public class DtoA { }
    [System.Text.Json.Serialization.JsonSerializable(typeof(EricksonLopez.Result.Result<DtoA>))]
    public partial class AppJsonContext : System.Text.Json.Serialization.JsonSerializerContext { }
}
namespace ModuleB
{
    public class DtoB { }
    [System.Text.Json.Serialization.JsonSerializable(typeof(EricksonLopez.Result.Result<DtoB>))]
    public partial class AppJsonContext : System.Text.Json.Serialization.JsonSerializerContext { }
}
";
        var (hintSources, hintDiags) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(sameNameDiffNs);
        hintDiags.Should().BeEmpty();
        hintSources.Should().HaveCount(2);
        hintSources[0].HintName.Should().Be("AppJsonContextResultConverters.g.cs");
        hintSources[1].HintName.Should().Be("ModuleB_AppJsonContextResultConverters.g.cs");

        var suppressedSpecific = @"
namespace MyApp;
#pragma warning disable OTHER_ID, RESULT_GEN_001
[JsonSerializable(typeof(Result))]
public partial class SuppressedContext : JsonSerializerContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(suppressedSpecific).Diagnostics.Should().BeEmpty();

        var suppressedAll = @"
namespace MyApp;
#pragma warning disable
[JsonSerializable(typeof(Result))]
public partial class SuppressedAllContext : JsonSerializerContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(suppressedAll).Diagnostics.Should().BeEmpty();

        var restored = @"
namespace MyApp;
#pragma warning disable RESULT_GEN_001
#pragma warning restore RESULT_GEN_001
#pragma warning disable OTHER_ONLY
[JsonSerializable(typeof(Result))]
public partial class RestoredContext : JsonSerializerContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(restored).Diagnostics.Should().HaveCount(1);

        var splitPartials = @"
namespace MyApp;
public class SplitDto { }
[JsonSerializable(typeof(Result<SplitDto>))]
public partial class SplitContext : JsonSerializerContext { }
[System.Serializable]
public partial class SplitContext : JsonSerializerContext { }
";
        GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(splitPartials).Sources.Should().HaveCount(1);
    }

    private static string? FindSystemTextJsonSourceGeneratorDll()
    {
        var dotnetRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "..", "..", ".."));
        var packsDir = Path.Combine(dotnetRoot, "packs", "Microsoft.NETCore.App.Ref");
        if (!Directory.Exists(packsDir))
        {
            return null;
        }

        string majorPrefix = Environment.Version.Major.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".";
        var allCandidates = Directory.EnumerateFiles(packsDir, "System.Text.Json.SourceGeneration.dll", SearchOption.AllDirectories)
            .OrderByDescending(static p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return allCandidates.FirstOrDefault(p =>
                   Path.GetRelativePath(packsDir, p).StartsWith(majorPrefix, StringComparison.OrdinalIgnoreCase))
               ?? allCandidates.FirstOrDefault();
    }
}
