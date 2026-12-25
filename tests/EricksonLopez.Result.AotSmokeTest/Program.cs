// Copyright © Erickson Lopez. MIT License.
// NativeAOT Smoke Test — EricksonLopez.Result
// This program is compiled and published with PublishAot=true in CI to validate
// that the Result core and AspNetCore packages are genuinely NativeAOT-compatible.
//
// The test is intentionally minimal: it exercises every top-level API path
// (success, failure, error construction, monadic operations, HTTP options) in a
// way that forces the NativeAOT compiler (ILC) to analyze every referenced code
// path. If any API secretly relies on reflection or dynamic code, the ILC will
// emit IL2026 / IL3050 warnings that are treated as errors in the workflow.
//
// Exit codes:
//   0  — all validations passed
//   1  — a validation assertion failed (prints the failure message to stderr)
using System;
using System.Collections.Immutable;
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenTelemetry;
using Microsoft.AspNetCore.Http;

Console.WriteLine("=== EricksonLopez.Result NativeAOT Smoke Test ===");
Console.WriteLine($"Runtime: {System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier}");
Console.WriteLine($"Framework: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
Console.WriteLine();

int failureCount = 0;

void Assert(bool condition, string testName, string? failureMessage = null)
{
    if (condition)
    {
        Console.WriteLine($"  [PASS] {testName}");
    }
    else
    {
        Console.Error.WriteLine($"  [FAIL] {testName}: {failureMessage ?? "assertion failed"}");
        failureCount++;
    }
}


Console.WriteLine("--- 1. Result (non-generic) ---");
var success = Result.Success();
Assert(success.IsSuccess, "Result.Success().IsSuccess == true");
Assert(!success.IsFailure, "Result.Success().IsFailure == false");
Assert(!success.IsUninitialized, "Result.Success().IsUninitialized == false");

var error = Error.Failure("Smoke.Failure", "Smoke test failure");
var failure = Result.Failure(error);
Assert(!failure.IsSuccess, "Result.Failure().IsSuccess == false");
Assert(failure.IsFailure, "Result.Failure().IsFailure == true");
Assert(failure.Error.Code == "Smoke.Failure", $"Result.Failure().Error.Code == 'Smoke.Failure', got '{failure.Error.Code}'");

var defaultResult = default(Result);
Assert(defaultResult.IsUninitialized, "default(Result).IsUninitialized == true");
Assert(!defaultResult.IsSuccess, "default(Result).IsSuccess == false");


Console.WriteLine("--- 2. Result<T> (generic) ---");
var successT = Result.Success(42);
Assert(successT.IsSuccess, "Result<int>.Success(42).IsSuccess == true");
Assert(successT.Value == 42, $"Result<int>.Success(42).Value == 42, got {successT.Value}");

var failureT = Result.Failure<int>(error);
Assert(failureT.IsFailure, "Result<int>.Failure().IsFailure == true");
Assert(failureT.Error.Code == "Smoke.Failure", "Result<int>.Failure().Error.Code matches");

var defaultT = default(Result<string>);
Assert(defaultT.IsUninitialized, "default(Result<string>).IsUninitialized == true");


Console.WriteLine("--- 3. Monadic operations ---");
var mapped = successT.Map(x => x * 2);
Assert(mapped.IsSuccess && mapped.Value == 84, $"Map(x=>x*2): expected 84, got {(mapped.IsSuccess ? mapped.Value : "failure")}");

var bound = successT.Bind(x => x > 0 ? Result.Success(x.ToString(System.Globalization.CultureInfo.InvariantCulture)) : Result.Failure<string>(error));
Assert(bound.IsSuccess && bound.Value == "42", $"Bind: expected '42', got {(bound.IsSuccess ? bound.Value : "failure")}");

var matched = successT.Match(onSuccess: v => $"ok:{v}", onFailure: e => $"err:{e.Code}");
Assert(matched == "ok:42", $"Match on success: expected 'ok:42', got '{matched}'");

var matchedFailure = failureT.Match(onSuccess: v => $"ok:{v.ToString(System.Globalization.CultureInfo.InvariantCulture)}", onFailure: e => $"err:{e.Code}");
Assert(matchedFailure == "err:Smoke.Failure", $"Match on failure: expected 'err:Smoke.Failure', got '{matchedFailure}'");

var ensured = successT.Ensure(x => x > 0, Error.Validation("Smoke.Range", "Must be positive"));
Assert(ensured.IsSuccess, "Ensure(true predicate) keeps success");

var ensuredFail = successT.Ensure(x => x < 0, Error.Validation("Smoke.Range", "Must be negative"));
Assert(ensuredFail.IsFailure, "Ensure(false predicate) converts to failure");

var recovered = failureT.Recover(_ => Result.Success(0));
Assert(recovered.IsSuccess && recovered.Value == 0, $"Recover: expected 0, got {(recovered.IsSuccess ? recovered.Value : "failure")}");


Console.WriteLine("--- 4. TryGetValue / TryGetError ---");
bool gotValue = successT.TryGetValue(out var value);
Assert(gotValue && value == 42, $"TryGetValue on success: {gotValue}, value={value}");

bool gotError = failureT.TryGetError(out var err);
Assert(gotError && err?.Code == "Smoke.Failure", $"TryGetError on failure: {gotError}");


Console.WriteLine("--- 5. Error construction ---");
var richError = Error.Create("Order.Expired", "Order has expired")
    .WithType(ErrorType.Domain)
    .WithSeverity(ErrorSeverity.Warning)
    .WithRetryability(ErrorRetryability.Permanent)
    .WithCorrelationId("corr-123")
    .WithMetadata("orderId", "ORD-001")
    .Build();

Assert(richError.Code == "Order.Expired", $"ErrorBuilder.Code: '{richError.Code}'");
Assert(richError.Type == ErrorType.Domain, $"ErrorBuilder.Type: {richError.Type}");
Assert(richError.Severity == ErrorSeverity.Warning, $"ErrorBuilder.Severity: {richError.Severity}");
Assert(richError.Retryability == ErrorRetryability.Permanent, $"ErrorBuilder.Retryability: {richError.Retryability}");
Assert(richError.CorrelationId == "corr-123", $"ErrorBuilder.CorrelationId: '{richError.CorrelationId}'");
Assert(richError.HasMetadata, "ErrorBuilder.HasMetadata == true");

// Use ErrorBuilder (via Error.Create()) to access WithInnerError —
// Error.Validation() returns a built Error; only ErrorBuilder has With*() methods.
var withInner = Error.Create("Parent.Error", "Parent")
    .WithType(ErrorType.Validation)
    .WithInnerError(Error.Validation("Child.Error", "Child 1"))
    .WithInnerError(Error.Validation("Child.Error2", "Child 2"))
    .Build();
Assert(withInner.InnerErrors.Length == 2, $"WithInnerError count: expected 2, got {withInner.InnerErrors.Length}");


Console.WriteLine("--- 6. Well-known error factories ---");
var errFailure = Error.Failure("F", "Failure");
var errValidation = Error.Validation("V", "Validation");
var errNotFound = Error.NotFound("NF", "Not Found");
var errConflict = Error.Conflict("C", "Conflict");
var errUnauthorized = Error.Unauthorized("U", "Unauthorized");
var errForbidden = Error.Forbidden("FB", "Forbidden");
var errUnavailable = Error.Unavailable("UA", "Unavailable");
var errUnexpected = Error.Unexpected("UX", "Unexpected");
Assert(errFailure.Type == ErrorType.Failure, "Error.Failure().Type");
Assert(errValidation.Type == ErrorType.Validation, "Error.Validation().Type");
Assert(errNotFound.Type == ErrorType.NotFound, "Error.NotFound().Type");
Assert(errConflict.Type == ErrorType.Conflict, "Error.Conflict().Type");
Assert(errUnauthorized.Type == ErrorType.Unauthorized, "Error.Unauthorized().Type");
Assert(errForbidden.Type == ErrorType.Forbidden, "Error.Forbidden().Type");
Assert(errUnavailable.Type == ErrorType.Unavailable, "Error.Unavailable().Type");
Assert(errUnexpected.Type == ErrorType.Unexpected, "Error.Unexpected().Type");


Console.WriteLine("--- 7. Result.Combine ---");
var r1 = Result.Success();
var r2 = Result.Success();
var r3 = Result.Failure(Error.Validation("V1", "Error 1"));
var r4 = Result.Failure(Error.Validation("V2", "Error 2"));

var allSuccess = Result.Combine(r1, r2);
Assert(allSuccess.IsSuccess, "Combine(all success) is success");

var mixed = Result.Combine(r1, r3, r4);
Assert(mixed.IsFailure, "Combine(with failures) is failure");
Assert(mixed.Error.InnerErrors.Length == 2, $"Combine errors count: expected 2, got {mixed.Error.InnerErrors.Length}");


Console.WriteLine("--- 8. AspNetCore — ResultHttpOptions ---");
var options = new ResultHttpOptions();
Assert(options.DefaultSuccessStatusCode == StatusCodes.Status204NoContent, "DefaultSuccessStatusCode == 204");
Assert(!options.IncludeTraceId, "IncludeTraceId defaults to false (secure-by-default)");
Assert(!options.IncludeDescription, "IncludeDescription defaults to false (secure-by-default)");
Assert(options.TypeUriBase == "about:blank", "TypeUriBase defaults to 'about:blank'");

// Verify public StatusCodeMap property reflects the expected defaults.
// GetFrozenStatusCodeMap() and IsFrozen are internal; test the observable public behavior.
var statusCodeMap = options.StatusCodeMap;
Assert(statusCodeMap.ContainsKey(ErrorType.Failure), "StatusCodeMap has ErrorType.Failure");
Assert(statusCodeMap[ErrorType.Validation] == StatusCodes.Status400BadRequest, $"Validation→400, got {statusCodeMap[ErrorType.Validation]}");
Assert(statusCodeMap[ErrorType.NotFound] == StatusCodes.Status404NotFound, $"NotFound→404");
Assert(statusCodeMap[ErrorType.Unauthorized] == StatusCodes.Status401Unauthorized, "Unauthorized→401");
Assert(statusCodeMap[ErrorType.Custom] == StatusCodes.Status500InternalServerError, $"Custom→500, got {statusCodeMap[ErrorType.Custom]}");

// Verify mutations are guarded: configure a custom mapping then verify it is reflected
options.ConfigureStatusCode(ErrorType.Domain, StatusCodes.Status422UnprocessableEntity);
Assert(options.StatusCodeMap[ErrorType.Domain] == StatusCodes.Status422UnprocessableEntity, "ConfigureStatusCode sets Domain→422");


Console.WriteLine("--- 9. Error equality and ToString ---");
var e1 = Error.Failure("Code.A", "Desc A");
var e2 = Error.Failure("Code.A", "Desc A");
var e3 = Error.Failure("Code.B", "Desc B");
Assert(e1.Equals(e2), "Same-code errors are equal");
Assert(!e1.Equals(e3), "Different-code errors are not equal");
Assert(e1 == e2, "== operator works");
Assert(e1 != e3, "!= operator works");
Assert(e1.GetHashCode() == e2.GetHashCode(), "Equal errors have same hash code");

var str = e1.ToString();
Assert(str.Contains("Code.A"), $"Error.ToString() contains code: '{str}'");


Console.WriteLine("--- 10. Implicit conversions ---");
Result<int> fromValue = 99;
Assert(fromValue.IsSuccess && fromValue.Value == 99, "implicit (int → Result<int>) from value");

Result<int> fromError = Error.Failure("Impl.Error", "Implicit");
Assert(fromError.IsFailure, "implicit (Error → Result<int>) from error");


Console.WriteLine("--- 11. Deconstruct ---");
var (isOk, val, decError) = successT;
Assert(isOk && val == 42 && decError == null, $"Deconstruct success: isOk={isOk}, val={val}, error={decError}");

var (isFail, failVal, failDecError) = failureT;
Assert(!isFail && failDecError != null, $"Deconstruct failure: isFail={isFail}, error={failDecError?.Code}");

// ─── 12. AspNetCore ProblemDetails with InnerErrors (RESULT-AUDIT-AOT-001) ─

Console.WriteLine("--- 12. AspNetCore ProblemDetails with InnerErrors (AOT) ---");
var compoundError = Error.Create("Order.Invalid", "Validation failed")
    .WithType(ErrorType.Validation)
    .WithMetadata("attemptCount", 3)
    .WithMetadata("isRetryable", true)
    .WithMetadata("requestId", Guid.Empty)
    .WithInnerError(Error.Validation("Order.Name", "Name required"))
    .WithInnerError(Error.Validation("Order.Total", "Total must be positive"))
    .Build();
var compoundFailure = Result.Failure(compoundError);
var httpOptions = new ResultHttpOptions { IncludeDescription = true, IncludeMetadata = true };
var problemResult = (Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult)compoundFailure.ToProblemDetails(httpOptions);
var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
services.AddResultHttpOptions(o =>
{
    o.IncludeDescription = true;
    o.IncludeMetadata = true;
});
var aotHttpJsonOptions = new Microsoft.AspNetCore.Http.Json.JsonOptions();
foreach (var descriptor in services)
{
    if (descriptor.ImplementationInstance is Microsoft.Extensions.Options.IConfigureOptions<Microsoft.AspNetCore.Http.Json.JsonOptions> configureJson)
    {
        configureJson.Configure(aotHttpJsonOptions);
    }
}
var problemTypeInfo = aotHttpJsonOptions.SerializerOptions.GetTypeInfo(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails));
var problemJson = System.Text.Json.JsonSerializer.Serialize(
    problemResult.ProblemDetails,
    problemTypeInfo);
Assert(problemJson.Contains("Order.Invalid") && problemJson.Contains("Order.Name") && problemJson.Contains("attemptCount"),
    $"ProblemDetails with InnerErrors and primitive Metadata serialized under AOT: {problemJson}");

// ─── 13. All 12 AOT-Compatible Ecosystem Packages (RESULT-AUDIT-AOT-002) ──

Console.WriteLine("--- 13. Ecosystem Packages AOT Verification ---");

// Generic: Result<TValue, TError>
var genericOk = EricksonLopez.Result.Generic.Result<int, string>.Success(100);
Assert(genericOk.IsSuccess && genericOk.Value == 100, "EricksonLopez.Result.Generic Result<int, string>.Success");

// Maybe: Maybe<T>
var someVal = EricksonLopez.Result.Maybe.Maybe<string>.From("hello-aot");
var maybeAsResult = someVal.ToResult(Error.NotFound("Maybe.Empty", "Empty"));
Assert(maybeAsResult.IsSuccess && maybeAsResult.Value == "hello-aot", "EricksonLopez.Result.Maybe ToResult");

// OpenTelemetry: ResultMetrics + TraceOutcome
using var activity = new System.Diagnostics.Activity("AotSmokeOp").Start();
var traced = successT.TraceOutcome("AotSmokeOp", activity);
EricksonLopez.Result.OpenTelemetry.ResultMetrics.StaticTrackSuccess("AotSmokeOp");
Assert(traced.IsSuccess, "EricksonLopez.Result.OpenTelemetry TraceOutcome & ResultMetrics");

// Serialization: ResultJsonSerializerContext.Default & ResultOfTJsonConverter<T>(JsonTypeInfo<T>) (Native AOT)
var serializedResult = System.Text.Json.JsonSerializer.Serialize(
    Result.Success(),
    EricksonLopez.Result.Serialization.ResultJsonSerializerContext.Default.Result);
var deserializedResult = System.Text.Json.JsonSerializer.Deserialize(
    serializedResult,
    EricksonLopez.Result.Serialization.ResultJsonSerializerContext.Default.Result);
var serializedFailedResult = System.Text.Json.JsonSerializer.Serialize(
    compoundFailure,
    EricksonLopez.Result.Serialization.ResultJsonSerializerContext.Default.Result);
var deserializedFailedResult = System.Text.Json.JsonSerializer.Deserialize(
    serializedFailedResult,
    EricksonLopez.Result.Serialization.ResultJsonSerializerContext.Default.Result);
Assert(deserializedResult.IsSuccess && deserializedFailedResult.IsFailure && deserializedFailedResult.Error.Code == "Order.Invalid",
    "EricksonLopez.Result.Serialization ResultJsonSerializerContext.Default roundtrip");

var typedConverter = new EricksonLopez.Result.Serialization.ResultOfTJsonConverter<int>(
    EricksonLopez.Result.AotSmokeTest.AotSmokeJsonContext.Default.Int32);
var typedOptions = new System.Text.Json.JsonSerializerOptions
{
    TypeInfoResolver = EricksonLopez.Result.AotSmokeTest.AotSmokeJsonContext.Default
};
using var typedOkBuffer = new System.IO.MemoryStream();
using (var writer = new System.Text.Json.Utf8JsonWriter(typedOkBuffer))
{
    typedConverter.Write(writer, Result.Success(42), typedOptions);
}
var typedOkReader = new System.Text.Json.Utf8JsonReader(typedOkBuffer.ToArray());
typedOkReader.Read();
var roundTrippedOk = typedConverter.Read(ref typedOkReader, typeof(Result<int>), typedOptions);

using var typedFailBuffer = new System.IO.MemoryStream();
using (var writer = new System.Text.Json.Utf8JsonWriter(typedFailBuffer))
{
    typedConverter.Write(writer, Result.Failure<int>(compoundError), typedOptions);
}
var typedFailReader = new System.Text.Json.Utf8JsonReader(typedFailBuffer.ToArray());
typedFailReader.Read();
var roundTrippedFail = typedConverter.Read(ref typedFailReader, typeof(Result<int>), typedOptions);
Assert(roundTrippedOk.IsSuccess && roundTrippedOk.Value == 42
    && roundTrippedFail.IsFailure && roundTrippedFail.Error.Code == "Order.Invalid",
    "EricksonLopez.Result.Serialization ResultOfTJsonConverter<int>(JsonTypeInfo<int>) AOT roundtrip");

// Testing: ShouldBeSuccess / ShouldBeFailure under Native AOT
var assertedVal = EricksonLopez.Result.Testing.ResultAssertions.ShouldBeSuccess(successT);
var assertedErr = EricksonLopez.Result.Testing.ResultAssertions.ShouldBeFailure(failureT);
Assert(assertedVal == 42 && assertedErr.Code == "Smoke.Failure", "EricksonLopez.Result.Testing assertions");

// FluentValidation
var fvFailure = new FluentValidation.Results.ValidationResult(new[]
{
    new FluentValidation.Results.ValidationFailure("Email", "Email is required") { ErrorCode = "Email.Required" }
});
var fvResult = EricksonLopez.Result.FluentValidation.FluentValidationResultExtensions.ToValidationResult(fvFailure);
Assert(fvResult.IsFailure && fvResult.Error.Code == "Validation.Failed", "EricksonLopez.Result.FluentValidation ToValidationResult");

// Polly
var pollyPipeline = new Polly.ResiliencePipelineBuilder<Result<int>>().Build();
var pollyResult = EricksonLopez.Result.Polly.PollyResultExtensions.ExecuteResultAsync(
    pollyPipeline,
    static _ => System.Threading.Tasks.ValueTask.FromResult(Result.Success(7)),
    System.Threading.CancellationToken.None).AsTask().GetAwaiter().GetResult();
Assert(pollyResult.IsSuccess && pollyResult.Value == 7, "EricksonLopez.Result.Polly ExecuteResultAsync");

// Dapr: ExecuteAsync verification for SUCCESS, DROP (HTTP 200 OK), and RETRY under Native AOT
var daprServiceCollection = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
Microsoft.Extensions.DependencyInjection.LoggingServiceCollectionExtensions.AddLogging(daprServiceCollection);
var daprServices = Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(daprServiceCollection);
var daprSuccessCtx = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = daprServices };
daprSuccessCtx.Response.Body = new System.IO.MemoryStream();
var daprHttpResult = EricksonLopez.Result.Dapr.DaprResultPubSubExtensions.ToDaprTopicResult(Result.Success());
daprHttpResult.ExecuteAsync(daprSuccessCtx).GetAwaiter().GetResult();
daprSuccessCtx.Response.Body.Position = 0;
var daprSuccessJson = new System.IO.StreamReader(daprSuccessCtx.Response.Body).ReadToEnd();

var daprDropCtx = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = daprServices };
daprDropCtx.Response.Body = new System.IO.MemoryStream();
var daprDropResult = EricksonLopez.Result.Dapr.DaprResultPubSubExtensions.ToDaprTopicResult(
    Result.Failure(Error.Validation("Msg.Invalid", "Permanent schema error")));
daprDropResult.ExecuteAsync(daprDropCtx).GetAwaiter().GetResult();
daprDropCtx.Response.Body.Position = 0;
var daprDropJson = new System.IO.StreamReader(daprDropCtx.Response.Body).ReadToEnd();
var daprRetryCtx = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = daprServices };
daprRetryCtx.Response.Body = new System.IO.MemoryStream();
var daprRetryResult = EricksonLopez.Result.Dapr.DaprResultPubSubExtensions.ToDaprTopicResult(
    Result.Failure(Error.Unavailable("Msg.Busy", "Temporary sidecar contention").WithRetryability(ErrorRetryability.Transient)));
daprRetryResult.ExecuteAsync(daprRetryCtx).GetAwaiter().GetResult();
daprRetryCtx.Response.Body.Position = 0;
var daprRetryJson = new System.IO.StreamReader(daprRetryCtx.Response.Body).ReadToEnd();

Assert(daprSuccessCtx.Response.StatusCode == 200
    && daprDropCtx.Response.StatusCode == 200 && daprDropJson.Contains("DROP")
    && daprRetryCtx.Response.StatusCode == 503,
    $"EricksonLopez.Result.Dapr ToDaprTopicResult AOT execution: okStatus={daprSuccessCtx.Response.StatusCode}, drop={daprDropJson}, retryStatus={daprRetryCtx.Response.StatusCode}");

// Grpc
var rpcEx = EricksonLopez.Result.Grpc.GrpcErrorMapper.ToRpcException(Error.NotFound("Grpc.Missing", "Missing"));
var roundTripGrpcErr = EricksonLopez.Result.Grpc.GrpcErrorMapper.ToError(rpcEx);
Assert(roundTripGrpcErr.Code == "Grpc.Missing" && roundTripGrpcErr.Type == ErrorType.NotFound, "EricksonLopez.Result.Grpc roundtrip");

// EntityFrameworkCore error codes
Assert(EricksonLopez.Result.EntityFrameworkCore.EntityFrameworkErrorCodes.MultipleEntitiesFound == "Database.MultipleEntitiesFound",
    "EricksonLopez.Result.EntityFrameworkCore loaded");

// OpenApi
var routeBuilder = new Microsoft.AspNetCore.Builder.RouteHandlerBuilder(
    Array.Empty<Microsoft.AspNetCore.Builder.IEndpointConventionBuilder>());
var openApiBuilder = EricksonLopez.Result.OpenApi.ResultOpenApiExtensions.ProducesResult<int>(routeBuilder);
Assert(openApiBuilder != null, "EricksonLopez.Result.OpenApi ProducesResult<int>");


Console.WriteLine();
if (failureCount > 0)
{
    Console.Error.WriteLine($"=== {failureCount} VALIDATION(S) FAILED ===");
    return 1;
}

Console.WriteLine("=== ALL VALIDATIONS PASSED ===");
return 0;

