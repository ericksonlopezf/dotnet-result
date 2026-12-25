# ADR-003: Native OpenTelemetry Activity & System.Diagnostics.Metrics Integration

## Status
Accepted

## Date
2026-07-28

- **Status**: Accepted
- **Date**: 2026-07-28
- **Authors**: Erickson Lopez

---

## Context

Cloud-native applications require distributed tracing and metrics observability without incurring performance overhead or tightly coupling core domain logic to external monitoring SDKs.

## Decision

We created a dedicated companion package `EricksonLopez.Result.OpenTelemetry` that integrates directly with standard BCL `System.Diagnostics.Activity` and `System.Diagnostics.Metrics.Meter` primitives.

## Consequences

### Positive
- Zero external monitoring SDK dependencies (uses built-in `System.Diagnostics` BCL APIs, referencing only `Microsoft.Extensions.DependencyInjection.Abstractions` for `AddResultMetrics()` DI registration).
- Direct integration with OpenTelemetry exporters (OTLP, Jaeger, Prometheus, Azure Monitor).
- Automatic tagging of `error.type`, `ericksonlopez.result.error.code`, `ericksonlopez.result.error.severity`, and `ericksonlopez.result.error.retryability` on active `Activity` spans, with `ResultTraceOptions` (`IncludeDescriptionInStatus = false` by default, `SetErrorStatusOnClientErrors = false` keeping 4xx client outcomes `ActivityStatusCode.Unset`) and `ResultMetrics` bounded tag cardinality (`CardinalityGuard`, cap 256 + `"_OTHER"` overflow bucket).
- Ambient `Activity.Current?.TraceId.ToHexString()` capture avoids trace-string allocations whenever tracing is inactive (`Activity.Current` is `null`) or when using `Error.Sentinel(...)`.
