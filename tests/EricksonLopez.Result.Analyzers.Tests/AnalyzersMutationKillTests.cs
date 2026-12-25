// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EricksonLopez.Result.Analyzers;
using Microsoft.CodeAnalysis;
using Xunit;

namespace EricksonLopez.Result.Analyzers.Tests;

public sealed class AnalyzersMutationKillTests
{
    [Fact]
    public async Task AllAnalyzers_WhenAnalyzingGeneratedFile_EmitZeroDiagnostics()
    {
        const string source = @"
using System;
using System.Collections.Generic;
using System.Linq;
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenTelemetry;

namespace EricksonLopez.Result.AspNetCore
{
    public static class TestEndpointExtensions
    {
        public static object AddResultEndpointFilter(this object endpoint) => endpoint;
    }
}

public static class ResultMediatRExtensions
{
    public static void AddResultExceptionBehavior(object services, Func<Exception, string> errorFactory) { }
}

public struct BigValue
{
    public long A, B, C, D, E, F, G, H;
}

public sealed class GeneratedViolations
{
    public Result<BigValue> ReturnDefaultGeneric() => default;
    public Result ReturnDefaultNonGeneric() => default;

    public void Run(ResultHttpOptions options, object endpoint, object services)
    {
        if (Result.Success()) { }
        if (default(Result)) { }

        int captured = 1;
        _ = Result.Success(1).Map(x => x + captured);

        _ = new HashSet<Error>();
        options.IncludeDescription = true;
        _ = TestEndpointExtensions.AddResultEndpointFilter(endpoint);
        ResultMediatRExtensions.AddResultExceptionBehavior(services, ex => ex.Message);

        var builder = Error.Create(""c"", ""d"");
        builder.WithType(ErrorType.Domain);

        var e1 = Error.Failure(""e1"", ""1"");
        var e2 = Error.Failure(""e2"", ""2"");
        _ = Error.Create(""p"", ""d"").WithInnerError(e1).WithInnerError(e2);

        _ = Error.Failure(""m"", ""d"")
            .WithMetadata(""a"", 1)
            .WithMetadata(""b"", 2)
            .WithMetadata(""c"", 3);

        Result.Success().TraceOutcome(""Op"");
    }
}";

        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<BoolOperatorUsageAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<ClosureCaptureAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultReturnAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<EndpointFilterOpenApiAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<ErrorBuilderDiscardedReturnAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<HashSetErrorEqualityAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<IncludeDescriptionSecurityAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<InnerErrorChainingAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<LargeResultValueAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<MetadataChainingAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<ResultExceptionBehaviorMessageAnalyzer>(source));
        Assert.NotEmpty(await AnalyzerTestHelper.GetDiagnosticsAsync<TraceOutcomeWithoutMetricsAnalyzer>(source));

        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<BoolOperatorUsageAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<ClosureCaptureAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<DefaultResultBooleanConditionAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<DefaultResultReturnAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<EndpointFilterOpenApiAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<ErrorBuilderDiscardedReturnAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<HashSetErrorEqualityAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<IncludeDescriptionSecurityAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<InnerErrorChainingAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<LargeResultValueAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<MetadataChainingAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<ResultExceptionBehaviorMessageAnalyzer>(source));
        Assert.Empty(await AnalyzerTestHelper.GetDiagnosticsForGeneratedCodeAsync<TraceOutcomeWithoutMetricsAnalyzer>(source));
    }

    [Fact]
    public async Task BoolOperatorUsageAnalyzer_NonCanonicalBoolOverloadType_DoesNotReportResult013OrCrash()
    {
        const string source = @"
using EricksonLopez.Result;

public struct CustomBoolLike
{
    public static bool operator true(CustomBoolLike _) => true;
    public static bool operator false(CustomBoolLike _) => false;
}

public sealed class Caller
{
    public void Check()
    {
        if (new CustomBoolLike()) { }
        if (default(CustomBoolLike)) { }
        if (new Result()) { }
        if (Result.Success()) { }
    }
}";

        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<BoolOperatorUsageAnalyzer>(source);
        Assert.Single(diagnostics, d => d.Id == "RESULT013");
    }

    [Fact]
    public async Task DefaultResultBooleanConditionAnalyzer_NonCanonicalAndWrongArityResult_DoesNotReportResult014()
    {
        const string source = @"
namespace OtherNs
{
    public readonly struct Result
    {
        public static bool operator true(Result _) => false;
        public static bool operator false(Result _) => true;
    }

    public readonly struct Result<T1, T2>
    {
        public static bool operator true(Result<T1, T2> _) => false;
        public static bool operator false(Result<T1, T2> _) => true;
    }
}

namespace TestApp
{
    public sealed class Caller
    {
        public void Check()
        {
            if (new OtherNs.Result()) { }
            if (default(OtherNs.Result)) { }
            if (new OtherNs.Result<int, string>()) { }
            if (default(OtherNs.Result<int, string>)) { }
            if (default(EricksonLopez.Result.Result)) { }
        }
    }
}";

        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultBooleanConditionAnalyzer>(source);
        Assert.Single(diagnostics, d => d.Id == "RESULT014");
    }

    [Fact]
    public async Task HashSetErrorEqualityAnalyzer_KeyValuePairToDictionaryWithoutComparer_ReportsResult007AndImmutableUnionIsClean()
    {
        const string source = @"
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using EricksonLopez.Result;

public sealed class Caller
{
    public void Check(IEnumerable<KeyValuePair<Error, int>> pairs)
    {
        _ = pairs.ToDictionary();
        _ = ImmutableHashSet<Error>.Empty.Union(Array.Empty<Error>());
    }
}";

        var diagnostics = await AnalyzerTestHelper.GetDiagnosticsAsync<HashSetErrorEqualityAnalyzer>(source);
        var diag = Assert.Single(diagnostics, d => d.Id == "RESULT007");
        Assert.Contains("ToDictionary<Error>", diag.GetMessage(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DefaultResultReturnCodeFix_NewResultExpression_ReplacesWithResultSuccess()
    {
        const string genericSource = @"
using EricksonLopez.Result;

public sealed class Caller
{
    public Result<int> GetValue() => new Result<int>();
}";
        const string unitSource = @"
using EricksonLopez.Result;

public sealed class Caller
{
    public Result GetUnit() => new Result();
}";

        Assert.Single(await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultReturnAnalyzer>(genericSource), d => d.Id == "RESULT012");
        Assert.Single(await AnalyzerTestHelper.GetDiagnosticsAsync<DefaultResultReturnAnalyzer>(unitSource), d => d.Id == "RESULT012");

        var fixedGeneric = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(genericSource, "RESULT012");
        Assert.Contains("Result.Success(default(int)!)", fixedGeneric, StringComparison.Ordinal);

        var fixedUnit = await AnalyzerTestHelper.ApplyCodeFixAsync<DefaultResultReturnAnalyzer, DefaultResultReturnCodeFix>(unitSource, "RESULT012");
        Assert.Contains("Result.Success()", fixedUnit, StringComparison.Ordinal);
    }
}
