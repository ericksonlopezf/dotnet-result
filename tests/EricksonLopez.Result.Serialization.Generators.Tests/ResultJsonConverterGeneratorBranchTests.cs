// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace EricksonLopez.Result.Serialization.Generators.Tests;

public sealed class ResultJsonConverterGeneratorBranchTests
{
    [Fact]
    public void ResultTypeInfo_DiagnosticFieldsAndLocation_CoverAllEqualityAndHashBranches()
    {
        var spanA = new TextSpan(10, 5);
        var spanB = new TextSpan(20, 5);
        var lineA = new LinePositionSpan(new LinePosition(1, 2), new LinePosition(1, 7));
        var lineB = new LinePositionSpan(new LinePosition(2, 2), new LinePosition(2, 7));

        var baseInfo = new ResultTypeInfo("global::Foo", "Foo", "a.cs", spanA, lineA);
        var sameInfo = new ResultTypeInfo("global::Foo", "Foo", "a.cs", spanA, lineA);
        var diffPath = new ResultTypeInfo("global::Foo", "Foo", "b.cs", spanA, lineA);
        var diffSpan = new ResultTypeInfo("global::Foo", "Foo", "a.cs", spanB, lineA);
        var diffLine = new ResultTypeInfo("global::Foo", "Foo", "a.cs", spanA, lineB);
        var nullPath = new ResultTypeInfo("global::Foo", "Foo");

        baseInfo.Equals(sameInfo).Should().BeTrue();
        baseInfo.Equals(diffPath).Should().BeFalse();
        baseInfo.Equals(diffSpan).Should().BeFalse();
        baseInfo.Equals(diffLine).Should().BeFalse();
        baseInfo.Equals(nullPath).Should().BeFalse();

        baseInfo.GetHashCode().Should().Be(sameInfo.GetHashCode());
        baseInfo.GetHashCode().Should().NotBe(diffPath.GetHashCode());
        baseInfo.GetHashCode().Should().NotBe(diffSpan.GetHashCode());
        baseInfo.GetHashCode().Should().NotBe(diffLine.GetHashCode());

        nullPath.CreateDiagnosticLocation().Should().Be(Location.None);
        var loc = baseInfo.CreateDiagnosticLocation();
        loc.Should().NotBe(Location.None);
        loc.GetLineSpan().Path.Should().Be("a.cs");
    }

    [Fact]
    public void ContextInfo_EqualityAndHashCode_CoverAllFieldsAndOperators()
    {
        var t1 = new ResultTypeInfo("global::Foo", "Foo");
        var t2 = new ResultTypeInfo("global::Bar", "Bar");

        var c1 = new ContextInfo("CtxA", "Outer_CtxA", "global::Ns.Outer.CtxA", "Ns", true, ImmutableArray.Create(t1, t2));
        var c1Copy = new ContextInfo("CtxA", "Outer_CtxA", "global::Ns.Outer.CtxA", "Ns", true, ImmutableArray.Create(t1, t2));
        var cDiffName = new ContextInfo("CtxB", "Outer_CtxA", "global::Ns.Outer.CtxA", "Ns", true, ImmutableArray.Create(t1, t2));
        var cDiffPrefix = new ContextInfo("CtxA", "Other_CtxA", "global::Ns.Outer.CtxA", "Ns", true, ImmutableArray.Create(t1, t2));
        var cDiffFqn = new ContextInfo("CtxA", "Outer_CtxA", "global::Other.Outer.CtxA", "Ns", true, ImmutableArray.Create(t1, t2));
        var cDiffNs = new ContextInfo("CtxA", "Outer_CtxA", "global::Ns.Outer.CtxA", "Ns2", true, ImmutableArray.Create(t1, t2));
        var cDiffPub = new ContextInfo("CtxA", "Outer_CtxA", "global::Ns.Outer.CtxA", "Ns", false, ImmutableArray.Create(t1, t2));
        var cDiffLen = new ContextInfo("CtxA", "Outer_CtxA", "global::Ns.Outer.CtxA", "Ns", true, ImmutableArray.Create(t1));
        var cDiffOrder = new ContextInfo("CtxA", "Outer_CtxA", "global::Ns.Outer.CtxA", "Ns", true, ImmutableArray.Create(t2, t1));

        c1.Equals(c1Copy).Should().BeTrue();
        c1.Equals((object)c1Copy).Should().BeTrue();
        c1.Equals((object?)null).Should().BeFalse();
        c1.Equals(new object()).Should().BeFalse();
        c1.Equals(cDiffName).Should().BeFalse();
        c1.Equals(cDiffPrefix).Should().BeFalse();
        c1.Equals(cDiffFqn).Should().BeFalse();
        c1.Equals(cDiffNs).Should().BeFalse();
        c1.Equals(cDiffPub).Should().BeFalse();
        c1.Equals(cDiffLen).Should().BeFalse();
        c1.Equals(cDiffOrder).Should().BeFalse();

        (c1 == c1Copy).Should().BeTrue();
        (c1 != cDiffName).Should().BeTrue();
        c1.GetHashCode().Should().Be(c1Copy.GetHashCode());
        c1.GetHashCode().Should().NotBe(cDiffName.GetHashCode());
        c1.GetHashCode().Should().NotBe(cDiffNs.GetHashCode());
        c1.GetHashCode().Should().NotBe(cDiffOrder.GetHashCode());

        int expectedHash;
        unchecked
        {
            expectedHash = 17;
            expectedHash = expectedHash * 31 + "CtxA".GetHashCode();
            expectedHash = expectedHash * 31 + "Outer_CtxA".GetHashCode();
            expectedHash = expectedHash * 31 + "global::Ns.Outer.CtxA".GetHashCode();
            expectedHash = expectedHash * 31 + "Ns".GetHashCode();
            expectedHash = expectedHash * 31 + 1;
            expectedHash = expectedHash * 31 + t1.GetHashCode();
            expectedHash = expectedHash * 31 + t2.GetHashCode();
        }
        c1.GetHashCode().Should().Be(expectedHash);
    }

    [Fact]
    public void Emits_AutoGeneratedHeaders_And_ThrowsInvalidOperationException_WhenTypeInfoMissingAtRuntime()
    {
        var source = @"
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using EricksonLopez.Result;

namespace MissingInfoNs;

public sealed class OrderItem { }

[JsonSerializable(typeof(Result<OrderItem>))]
public partial class IncompleteContext : JsonSerializerContext
{
    public static IncompleteContext Default { get; } = new();
    public IncompleteContext() : base(new JsonSerializerOptions()) { }
    public IncompleteContext(JsonSerializerOptions options) : base(options) { }
    protected override JsonSerializerOptions? GeneratedSerializerOptions => Options;
    public override JsonTypeInfo? GetTypeInfo(Type type) => null;
}

public static class Runner
{
    public static void Invoke()
    {
        var opts = new JsonSerializerOptions();
        opts.AddIncompleteContextResultConverters();
    }

    public static void InvokeNull()
    {
        JsonSerializerOptions? opts = null;
        opts!.AddIncompleteContextResultConverters();
    }

    public static void InvokeNullContext()
    {
        var opts = new JsonSerializerOptions();
        opts.AddIncompleteContextResultConverters(null!);
    }
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);
        diagnostics.Should().BeEmpty();
        sources.Should().HaveCount(1);

        var version = typeof(ResultJsonConverterGenerator).Assembly.GetName().Version!.ToString();
        var expected = $$"""
// <auto-generated />
#nullable enable

namespace MissingInfoNs;

/// <summary>
/// Generated extension methods for <see cref="global::MissingInfoNs.IncompleteContext"/> that register
/// AOT-compatible Result JSON converters without reflection.
/// </summary>
[System.CodeDom.Compiler.GeneratedCodeAttribute("EricksonLopez.Result.Serialization.Generators", "{{version}}")]
public static class IncompleteContextResultExtensions
{
    /// <summary>
    /// Adds all required Result JSON converters to the specified options using the default context instance.
    /// </summary>
    /// <param name="options">The serializer options to configure.</param>
    /// <returns>The same options instance for chaining.</returns>
    /// <exception cref="global::System.ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public static System.Text.Json.JsonSerializerOptions AddResultConverters(this System.Text.Json.JsonSerializerOptions options)
        => AddIncompleteContextResultConverters(options, global::MissingInfoNs.IncompleteContext.Default);

    /// <summary>
    /// Adds all required Result JSON converters for <see cref="global::MissingInfoNs.IncompleteContext"/> using its default context instance.
    /// Use this context-specific method to avoid overload ambiguity when multiple contexts share a namespace.
    /// </summary>
    /// <param name="options">The serializer options to configure.</param>
    /// <returns>The same options instance for chaining.</returns>
    /// <exception cref="global::System.ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public static System.Text.Json.JsonSerializerOptions AddIncompleteContextResultConverters(this System.Text.Json.JsonSerializerOptions options)
        => AddIncompleteContextResultConverters(options, global::MissingInfoNs.IncompleteContext.Default);

    /// <summary>
    /// Adds all required Result JSON converters for <see cref="global::MissingInfoNs.IncompleteContext"/> using the specified context instance.
    /// </summary>
    /// <param name="options">The serializer options to configure.</param>
    /// <param name="context">The source-generated serializer context supplying <c>JsonTypeInfo&lt;T&gt;</c> metadata.</param>
    /// <returns>The same options instance for chaining.</returns>
    /// <exception cref="global::System.ArgumentNullException"><paramref name="options"/> or <paramref name="context"/> is <see langword="null"/>.</exception>
    /// <exception cref="global::System.InvalidOperationException">A required <c>JsonTypeInfo&lt;T&gt;</c> entry is not registered on <paramref name="context"/>.</exception>
    public static System.Text.Json.JsonSerializerOptions AddIncompleteContextResultConverters(this System.Text.Json.JsonSerializerOptions options, global::MissingInfoNs.IncompleteContext context)
    {
        if (options is null) throw new System.ArgumentNullException(nameof(options));
        if (context is null) throw new System.ArgumentNullException(nameof(context));

        options.Converters.Add(new EricksonLopez.Result.Serialization.ResultJsonConverter());
        options.Converters.Add(new EricksonLopez.Result.Serialization.ErrorJsonConverter());
        options.Converters.Add(new EricksonLopez.Result.Serialization.ResultOfTJsonConverter<global::MissingInfoNs.OrderItem>((System.Text.Json.Serialization.Metadata.JsonTypeInfo<global::MissingInfoNs.OrderItem>)(context.GetTypeInfo(typeof(global::MissingInfoNs.OrderItem)) ?? throw new System.InvalidOperationException("JsonTypeInfo for 'global::MissingInfoNs.OrderItem' is not registered on 'global::MissingInfoNs.IncompleteContext'."))));
        return options;
    }
}

""";
        var text = sources[0].SourceText.ToString();
        text.ReplaceLineEndings("\n").Should().Be(expected.ReplaceLineEndings("\n"));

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
            "MissingTypeInfoRuntimeTest",
            new[] { CSharpSyntaxTree.ParseText(source) },
            trustedAssemblies,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ResultJsonConverterGenerator().AsSourceGenerator());
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var genDiagnostics);
        genDiagnostics.Should().BeEmpty();
        outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        using var pe = new MemoryStream();
        outputCompilation.Emit(pe).Success.Should().BeTrue();
        pe.Position = 0;
        var asm = Assembly.Load(pe.ToArray());
        var invoke = asm.GetType("MissingInfoNs.Runner")!.GetMethod("Invoke")!;
        var tie = Assert.Throws<TargetInvocationException>(() => invoke.Invoke(null, null));
        var ioe = Assert.IsType<InvalidOperationException>(tie.InnerException);
        ioe.Message.Should().Contain("OrderItem").And.Contain("IncompleteContext");

        var invokeNull = asm.GetType("MissingInfoNs.Runner")!.GetMethod("InvokeNull")!;
        var tieNull = Assert.Throws<TargetInvocationException>(() => invokeNull.Invoke(null, null));
        var ane = Assert.IsType<ArgumentNullException>(tieNull.InnerException);
        ane.ParamName.Should().Be("options");

        var invokeNullCtx = asm.GetType("MissingInfoNs.Runner")!.GetMethod("InvokeNullContext")!;
        var tieNullCtx = Assert.Throws<TargetInvocationException>(() => invokeNullCtx.Invoke(null, null));
        var aneCtx = Assert.IsType<ArgumentNullException>(tieNullCtx.InnerException);
        aneCtx.ParamName.Should().Be("context");
    }
}
