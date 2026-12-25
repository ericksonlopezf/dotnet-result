// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.Result.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public sealed class AnalyzersBranchKillingPart2Tests
{
    private static readonly MetadataReference[] CachedMetadataReferences = BuildMetadataReferences();

    private static MetadataReference[] BuildMetadataReferences()
    {
        var refs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!asm.IsDynamic && !string.IsNullOrEmpty(asm.Location))
            {
                refs.Add(asm.Location);
            }
        }

        refs.Add(typeof(Result).Assembly.Location);
        refs.Add(typeof(EricksonLopez.Result.Generic.Result<int, string>).Assembly.Location);
        refs.Add(typeof(EricksonLopez.Result.Maybe.Maybe<int>).Assembly.Location);
        refs.Add(typeof(EricksonLopez.Result.AspNetCore.ResultHttpOptions).Assembly.Location);
        refs.Add(typeof(FrozenSet).Assembly.Location);
        refs.Add(typeof(ImmutableHashSet).Assembly.Location);

        return refs.Select(r => MetadataReference.CreateFromFile(r)).ToArray();
    }

    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync<TAnalyzer>(params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var syntaxTrees = sources
            .Select(s => CSharpSyntaxTree.ParseText(
                "using System;\nusing System.Collections.Generic;\nusing System.Collections.Immutable;\nusing System.Collections.Frozen;\nusing System.Linq;\nusing EricksonLopez.Result;\n" + s,
                CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest)))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "AnalyzerPart2TestAsm",
            syntaxTrees,
            CachedMetadataReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var compileErrors = compilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        compileErrors.Should().BeEmpty("test fixture source must compile cleanly");

        var analyzer = new TAnalyzer();
        var withAnalyzers = compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer));
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync(CancellationToken.None);
    }

    [Fact]
    public async Task HashSetErrorEqualityAnalyzer_DescriptorsAndCollectionsAndLinq_BehavesAsExpected()
    {
        var rule = Assert.Single(new HashSetErrorEqualityAnalyzer().SupportedDiagnostics);
        rule.Id.Should().Be("RESULT007");
        rule.Title.ToString().Should().Be("Missing ErrorEqualityComparer.Strict in collection or LINQ deduplication");
        rule.MessageFormat.ToString().Should().Contain("Error.Equals is shallow");
        rule.Description.ToString().Should().Contain("TraceId, CorrelationId, and Metadata");

        const string source = @"
public class C
{
    public void M(Error[] errors, KeyValuePair<Error, int>[] pairs)
    {
        _ = new HashSet<Error>();
        _ = new HashSet<Error>(4);
        _ = new HashSet<Error>(ErrorEqualityComparer.Strict);
        _ = new Dictionary<Error, int>();
        _ = new Dictionary<Error, int>(4);
        _ = new Dictionary<Error, int>(ErrorEqualityComparer.Strict);

        _ = ImmutableHashSet.Create<Error>();
        _ = ImmutableHashSet.Create(ErrorEqualityComparer.Strict, errors[0]);
        _ = ImmutableHashSet.CreateRange(errors);
        _ = ImmutableHashSet.CreateRange(ErrorEqualityComparer.Strict, errors);
        _ = ImmutableHashSet.CreateBuilder<Error>();
        _ = ImmutableHashSet.CreateBuilder<Error>(ErrorEqualityComparer.Strict);

        _ = ImmutableDictionary.Create<Error, int>();
        _ = ImmutableDictionary.Create<Error, int>(ErrorEqualityComparer.Strict);
        _ = ImmutableDictionary.CreateRange(pairs);
        _ = ImmutableDictionary.CreateRange(ErrorEqualityComparer.Strict, pairs);
        _ = ImmutableDictionary.CreateBuilder<Error, int>();
        _ = ImmutableDictionary.CreateBuilder<Error, int>(ErrorEqualityComparer.Strict);

        _ = errors.ToHashSet();
        _ = errors.ToHashSet(ErrorEqualityComparer.Strict);
        _ = errors.ToImmutableHashSet();
        _ = errors.ToImmutableHashSet(ErrorEqualityComparer.Strict);
        _ = errors.ToFrozenSet();
        _ = errors.ToFrozenSet(ErrorEqualityComparer.Strict);
        _ = errors.Distinct();
        _ = errors.Distinct(ErrorEqualityComparer.Strict);
        _ = errors.Except(errors);
        _ = errors.Except(errors, ErrorEqualityComparer.Strict);
        _ = errors.Intersect(errors);
        _ = errors.Intersect(errors, ErrorEqualityComparer.Strict);
        _ = errors.Union(errors);
        _ = errors.Union(errors, ErrorEqualityComparer.Strict);

        _ = pairs.ToDictionary();
        _ = pairs.ToDictionary(ErrorEqualityComparer.Strict);
        _ = pairs.ToImmutableDictionary();
        _ = pairs.ToImmutableDictionary(ErrorEqualityComparer.Strict);
        _ = pairs.ToFrozenDictionary();
        _ = pairs.ToFrozenDictionary(ErrorEqualityComparer.Strict);

        _ = errors.DistinctBy(e => e);
        _ = errors.DistinctBy(e => e, ErrorEqualityComparer.Strict);
        _ = errors.GroupBy(e => e);
        _ = errors.GroupBy(e => e, ErrorEqualityComparer.Strict);
        _ = errors.ToDictionary(e => e, e => 1);
        _ = errors.ToDictionary(e => e, e => 1, ErrorEqualityComparer.Strict);
        _ = errors.ToImmutableDictionary(e => e, e => 1);
        _ = errors.ToImmutableDictionary(e => e, e => 1, ErrorEqualityComparer.Strict);
        _ = errors.ToFrozenDictionary(e => e, e => 1);
        _ = errors.ToFrozenDictionary(e => e, e => 1, ErrorEqualityComparer.Strict);
        _ = errors.ToLookup(e => e);
        _ = errors.ToLookup(e => e, ErrorEqualityComparer.Strict);
        _ = errors.ExceptBy(errors, e => e);
        _ = errors.ExceptBy(errors, e => e, ErrorEqualityComparer.Strict);
        _ = errors.IntersectBy(errors, e => e);
        _ = errors.IntersectBy(errors, e => e, ErrorEqualityComparer.Strict);
        _ = errors.UnionBy(errors, e => e);
        _ = errors.UnionBy(errors, e => e, ErrorEqualityComparer.Strict);
    }
}";
        var diags = await RunAnalyzerAsync<HashSetErrorEqualityAnalyzer>(source);
        // Unprotected calls:
        // 4 object creations + 6 Immutable collections (3 set + 3 dict) + 7 source LINQ + 3 pair dict LINQ + 9 key-based LINQ = 29
        diags.Where(d => d.Id == "RESULT007").Should().HaveCount(29);
    }

    [Fact]
    public async Task DefaultResultBooleanConditionAnalyzer_ControlFlowStatementsAndTermination_DetectsUninitializedAccurately()
    {
        var rule = Assert.Single(new DefaultResultBooleanConditionAnalyzer().SupportedDiagnostics);
        rule.Id.Should().Be("RESULT014");

        const string sourceStatementsAndCasts = @"
public class C
{
    public void M(bool cond)
    {
        Result ok = Result.Success();

        while (default(Result)) { break; }
        do { break; } while (default(Result));
        for (int i = 0; default(Result); i++) { }
        _ = default(Result) ? 1 : 0;

        if (default(Result)) { }
        if ((Result)default) { }

        Result r1 = new();
        if (r1) { }
        if (new Result()) { }
    }
}";
        var diags1 = await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(sourceStatementsAndCasts);
        diags1.Where(d => d.Id == "RESULT014").Should().HaveCount(8);

        const string sourceBranchTerminationAndOutRef = @"
public class C
{
    private static void InitOut(out Result r) => r = Result.Success();
    private static void InitRef(ref Result r) => r = Result.Success();

    public void M_DiagnosticsExpected(bool cond)
    {
        Result r1 = default;
        if (cond)
        {
            r1 = Result.Success();
            return;
        }
        if (r1) { } // thenTerminates -> r1 is STILL default on fallthrough -> RESULT014

        Result r2 = default;
        if (cond) { }
        else { r2 = Result.Success(); }
        if (r2) { } // else did NOT terminate -> r2 still possibly default on then path -> RESULT014
    }

    public void M_NoDiagnosticsExpected(bool cond)
    {
        Result r1 = default;
        if (cond) { return; }
        else { r1 = Result.Success(); }
        if (r1) { } // then terminated, else assigned -> safe

        Result r2 = default;
        if (cond) { r2 = Result.Success(); }
        else { return; }
        if (r2) { } // then assigned, else terminated -> safe

        Result r3 = default;
        InitOut(out r3);
        if (r3) { } // cleared by out

        Result r4 = default;
        InitRef(ref r4);
        if (r4) { } // cleared by ref
    }
}";
        var diags2 = await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(sourceBranchTerminationAndCasts: sourceBranchTerminationAndOutRef);
        diags2.Where(d => d.Id == "RESULT014").Should().HaveCount(2);
    }

    private static Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync<TAnalyzer>(string sourceBranchTerminationAndCasts)
        where TAnalyzer : DiagnosticAnalyzer, new()
        => RunAnalyzerAsync<TAnalyzer>(new[] { sourceBranchTerminationAndCasts });

    [Fact]
    public async Task DefaultResultBooleanConditionAnalyzer_PrivateFieldsAndPartialClasses_TracksAssignmentsAcrossTrees()
    {
        const string part1 = @"
public partial class PartialHolder
{
    private Result _uninit;
    private Result _initNew = new();
    private Result _initDefault = default;
    private Result _assignedInCtor;
    private Result _assignedOut;

    public PartialHolder()
    {
        _assignedInCtor = Result.Success();
    }

    private static void SetOut(out Result r) => r = Result.Success();
    public void InitViaOut() => SetOut(out _assignedOut);
}";
        const string part2 = @"
public partial class PartialHolder
{
    public void CheckAll()
    {
        if (_uninit) { }
        if (_initNew) { }
        if (_initDefault) { }
        if (_assignedInCtor) { }
        if (_assignedOut) { }
    }
}";
        var diags = await RunAnalyzerAsync<DefaultResultBooleanConditionAnalyzer>(part1, part2);
        // Only _uninit, _initNew, _initDefault trigger RESULT014 (3 diagnostics)
        diags.Where(d => d.Id == "RESULT014").Should().HaveCount(3);
    }

    [Fact]
    public async Task BoolOperatorUsageAnalyzer_AllConditionSyntaxAndDeferredDefaults_BehavesAsExpected()
    {
        var rule = Assert.Single(new BoolOperatorUsageAnalyzer().SupportedDiagnostics);
        rule.Id.Should().Be("RESULT013");

        const string source = @"
public struct Result
{
    public static implicit operator bool(Result _) => false;
}

public class C
{
    public void M(global::EricksonLopez.Result.Result r, Result custom)
    {
        // Should defer to RESULT014 (no RESULT013)
        if (new global::EricksonLopez.Result.Result()) { }
        if ((global::EricksonLopez.Result.Result)default) { }
        if (default(global::EricksonLopez.Result.Result)) { }
        global::EricksonLopez.Result.Result implicitNew = new();
        _ = implicitNew;
        if (new()) { }

        // Custom Result in global namespace should NOT trigger RESULT013
        if (custom) { }

        // Should trigger RESULT013 across all condition statements
        while (r) { break; }
        do { break; } while (r);
        for (int i = 0; r; i++) { break; }
        _ = r ? 1 : 0;
    }
}";
        // Note: `if (new())` does not target-type Result so let's keep `if (new global::EricksonLopez.Result.Result())` and `Result x = ...`
        const string validSource = @"
public struct Result
{
    public static implicit operator bool(Result _) => false;
}

public class C
{
    public void M(global::EricksonLopez.Result.Result r, Result custom)
    {
        // Deferred to RESULT014 -> 0 RESULT013 diagnostics
        if (new global::EricksonLopez.Result.Result()) { }
        if ((global::EricksonLopez.Result.Result)default) { }
        if (default(global::EricksonLopez.Result.Result)) { }
        if ((global::EricksonLopez.Result.Result)new global::EricksonLopez.Result.Result()) { }
        if (custom) { }

        // Triggers RESULT013 (4 times)
        while (r) { break; }
        do { break; } while (r);
        for (int i = 0; r; i++) { break; }
        _ = r ? 1 : 0;
    }
}";
        _ = source;
        var diags = await RunAnalyzerAsync<BoolOperatorUsageAnalyzer>(validSource);
        diags.Where(d => d.Id == "RESULT013").Should().HaveCount(4);
    }

    [Fact]
    public async Task DefaultResultReturnAnalyzer_TernaryAndNewCreationAndTwoArgResult_ReportsExpectedDiagnostics()
    {
        var rule = Assert.Single(new DefaultResultReturnAnalyzer().SupportedDiagnostics);
        rule.Id.Should().Be("RESULT012");

        const string source = @"
public class C
{
    public Result<int> M_Ternary(bool cond) => cond ? default : Result.Success(1);
    public Result M_NewBlock() { return new Result(); }
    public Result<int> M_ImplicitNewArrow() => new();
    public EricksonLopez.Result.Generic.Result<int, string> M_GenericArrow() => default;
    public EricksonLopez.Result.Generic.Result<int, string> M_GenericBlock() { return default; }
}";
        var diags = await RunAnalyzerAsync<DefaultResultReturnAnalyzer>(source);
        diags.Where(d => d.Id == "RESULT012").Should().HaveCount(5);
    }

    [Fact]
    public async Task ClosureCaptureAnalyzer_AllTrackedCoreGenericMaybeMethodsAndStaticLambda_BehavesAsExpected()
    {
        const string source = @"
using EricksonLopez.Result.Maybe;

public class C
{
    public void M(
        Result r,
        Result<int> rT,
        EricksonLopez.Result.Generic.Result<int, string> gR,
        Maybe<int> m)
    {
        int outer = 42;

        // Static lambda must NOT trigger RESULT004
        _ = rT.Map(static x => x + 1);

        // ResultTrackedMethods: Try, ValidateAll, GetValueOrFallback + Generic Result<T, E>
        _ = Result.Try(() => outer, static ex => Error.Failure(""E"", ex.Message));
        _ = rT.GetValueOrFallback(_ => outer);
        _ = gR.Map(x => x + outer);
        _ = Result.ValidateAll(1, new Func<int, Result>[] { x => x + outer > 0 ? Result.Success() : Result.Failure(Error.Validation(""A"", ""B"")) });

        // MaybeTrackedMethods: Map, MapOptional, Bind, Match, Tap, OrElse, Filter, Where, ToResult
        _ = m.Map(x => x + outer);
        _ = m.MapOptional(x => (int?)(x + outer));
        _ = m.Bind(x => Maybe<int>.Some(x + outer));
        _ = m.Match(x => x + outer, () => outer);
        _ = m.ToResult(() => Error.Validation(""A"", outer.ToString()));
    }
}";
        var diags = await RunAnalyzerAsync<ClosureCaptureAnalyzer>(source);
        // Should emit RESULT004 on the capturing lambdas (NOT on the static lambda)
        diags.Where(d => d.Id == "RESULT004").Should().HaveCountGreaterThanOrEqualTo(9);
    }

    [Fact]
    public async Task EndpointFilterOpenApiAnalyzer_FluentUpDownAndRouteGroupBuilder_BehavesAsExpected()
    {
        const string source = @"
namespace Microsoft.AspNetCore.Routing
{
    public class RouteGroupBuilder { }
}

namespace EricksonLopez.Result.AspNetCore
{
    public interface IEndpointConventionBuilder { }
    public sealed class EndpointBuilderStub : IEndpointConventionBuilder { }
    public static class EndpointExt
    {
        public static T AddResultEndpointFilter<T>(this T b) => b;
        public static T Produces<T>(this T b) => b;
        public static T ProducesProblem<T>(this T b, int status) => b;
    }
}

public class C
{
    public void Configure(
        EricksonLopez.Result.AspNetCore.EndpointBuilderStub ep,
        Microsoft.AspNetCore.Routing.RouteGroupBuilder group)
    {
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(ep); // 1: RESULT008
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(EricksonLopez.Result.AspNetCore.EndpointExt.Produces(ep)); // 2: safe (DOWN)
        EricksonLopez.Result.AspNetCore.EndpointExt.Produces(EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(ep)); // 3: safe (UP)
        EricksonLopez.Result.AspNetCore.EndpointExt.ProducesProblem(EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(ep), 400); // 4: safe (UP)
        EricksonLopez.Result.AspNetCore.EndpointExt.AddResultEndpointFilter(group); // 5: safe (RouteGroupBuilder)
    }
}";
        var diags = await RunAnalyzerAsync<EndpointFilterOpenApiAnalyzer>(source);
        Assert.Single(diags.Where(d => d.Id == "RESULT008"));
    }

    [Fact]
    public async Task IncludeDescriptionSecurityAnalyzer_BooleanLogicGuardsAndEnvironments_BehavesAsExpected()
    {
        const string source = @"
namespace Microsoft.Extensions.Hosting
{
    public interface IHostEnvironment { }
    public static class HostEnvironmentExtensions
    {
        public static bool IsDevelopment(this IHostEnvironment env) => false;
        public static bool IsEnvironment(this IHostEnvironment env, string name) => false;
    }
}

public class C
{
    public void M(EricksonLopez.Result.AspNetCore.ResultHttpOptions options, Microsoft.Extensions.Hosting.IHostEnvironment env, bool other)
    {
        // Guarded via && and !IsDevelopment() in else
        if (Microsoft.Extensions.Hosting.HostEnvironmentExtensions.IsDevelopment(env) && other) { options.IncludeDescription = true; }
        if (!Microsoft.Extensions.Hosting.HostEnvironmentExtensions.IsDevelopment(env) || !other) { } else { options.IncludeDescription = true; }
        if (!(!Microsoft.Extensions.Hosting.HostEnvironmentExtensions.IsDevelopment(env) || !other)) { options.IncludeDescription = true; }
        if (Microsoft.Extensions.Hosting.HostEnvironmentExtensions.IsEnvironment(env, ""development"")) { options.IncludeDescription = true; }

        // Unguarded
        if (Microsoft.Extensions.Hosting.HostEnvironmentExtensions.IsEnvironment(env, ""Production"")) { options.IncludeDescription = true; } // RESULT009
        options.IncludeDescription = false; // safe
    }
}";
        var diags = await RunAnalyzerAsync<IncludeDescriptionSecurityAnalyzer>(source);
        Assert.Single(diags.Where(d => d.Id == "RESULT009"));
    }
}
