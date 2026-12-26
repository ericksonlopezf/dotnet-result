# ADR-022: Domain Errors Incremental Source Generator

## Status
Accepted

## Date
2026-09-08

## Context
Defining domain error factory methods manually in large domain models is repetitive and can lead to discrepancies between error codes, severity levels, localization keys, and parameter formats. While runtime reflection or configuration loading is common in enterprise systems, it violates the ecosystem's Native AOT and zero-allocation invariants.

## Decision
We implemented an incremental Roslyn source generator in `EricksonLopez.Result.DomainErrors.Generators`:
1. It monitors `AdditionalFiles` matching both `*.errors.json` and `*.domainerrors.json`.
2. It parses schema files with zero third-party dependencies using a strict RFC 8259 recursive-descent JSON parser (`DomainErrorJsonParser`, enforcing `MaxDepth = 32` and `MaxJsonLength = 1 MiB`) and emits diagnostics `RESULT_DOM_001` (invalid identifier, parameter type whitelist violation, or malformed format placeholder), `RESULT_DOM_002` (duplicate factory method), `RESULT_DOM_003` (malformed/oversized JSON), and `RESULT_DOM_004` (unrecognized `type`, `severity`, or `retryability` token).
3. It emits compile-time `public static partial class` definitions with C#-keyword-safe parameterized factory methods constructing immutable `Error` instances via `Error.Create(...)`, using pure value-equatable record models (`DomainErrorClassModel`, `DomainErrorModel`, `DomainErrorParameterModel`) for zero-retention incremental IDE caching.
4. It fully integrates with Native AOT, generates zero runtime overhead, and supports localization keys via `DescriptionKey`.

## Consequences
### Positive
- Strongly-typed, compile-time verified domain error factories.
- IDE auto-completion and documentation for all domain errors.
- Unconditional Native AOT compatibility with zero reflection.

### Negative / Trade-offs
- Consumers must configure `AdditionalFiles` in their project file to include `*.errors.json`.
