# ADR-026: Dapr Distributed State & PubSub Integration

## Status
Accepted

## Date
2026-09-08

## Context
Dapr (Distributed Application Runtime) is a cloud-native distributed application runtime widely used for microservice state management, service invocation, and event-driven pub/sub messaging. When interacting with Dapr state stores, operations can encounter missing entries, sidecar communication timeouts, and optimistic concurrency conflicts governed by ETags. In pub/sub subscriptions, message disposition must be signaled to the Dapr runtime via HTTP status codes (`ACK`, `RETRY`, `DROP`). Traditional exception throwing leads to thread contention, unhandled drops, and loss of domain error context.

## Decision
We created `EricksonLopez.Result.Dapr`:
1. **State Store Result Extensions**:
   - `GetStateWithResultAsync<T>` and `GetStateAndETagWithResultAsync<T>`: Retrieve state entries and ETags via `GetStateEntryAsync`, converting missing keys (even for non-nullable value types such as `int` or `bool` when ETag is empty) to `Error.NotFound(DaprErrorCodes.StateNotFound, ...)` without throwing.
   - `SaveStateWithResultAsync<T>` and `DeleteStateWithResultAsync`: Save or delete state with ETag optimistic concurrency enforcement (`TrySaveStateAsync` / `TryDeleteStateAsync`), mapping ETag mismatches (`false` return or `RpcException` `Aborted`/`FailedPrecondition`) to `Error.Conflict(DaprErrorCodes.EtagMismatch, ...)` with `ErrorRetryability.Transient`.
2. **Pub/Sub Topic Result Mapping**:
   - `ToDaprTopicResult(this Result)` and `ToDaprTopicResult<T>(this Result<T>)`: Translates `Result` outcomes into HTTP `IResult` responses matching the Dapr HTTP Pub/Sub specification:
     - `IsSuccess == true`: HTTP `200 OK` with `{"status":"SUCCESS"}` (`ACK`, message committed).
     - `IsFailure == true` and `Retryability == Transient`: HTTP `503 Service Unavailable` with `DaprErrorResponse("RETRY", ...)` (`RETRY`, triggers backoff redelivery).
     - `IsFailure == true` and `Retryability != Transient`: HTTP `200 OK` with `DaprErrorResponse("DROP", ...)` (`DROP`, instructs Dapr sidecar to drop or route to dead-letter topic rather than treating a `4xx` status as `RETRY`).
3. **Canonical Error Codes**: Standardized constants in `DaprErrorCodes` (`StateNotFound`, `EtagMismatch`, `SidecarUnavailable`, `OperationFailed`).

## Consequences
### Positive
- Idiomatic integration with cloud-native microservices orchestrated by Dapr.
- Eliminates exception control flow in high-throughput state storage and event processing.
- Preserves error retryability semantics, enabling automated Dapr broker redelivery without custom boilerplate.

### Negative / Trade-offs
- Introduces package dependency on `Dapr.Client` and `Dapr.AspNetCore`.
