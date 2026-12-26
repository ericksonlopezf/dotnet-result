# Progressive Showcase & Executable Reference Guide

Welcome to the official progressive showcase and architectural reference for the **`EricksonLopez.Result`** ecosystem.

This showcase represents the **living, executable documentation** of the public API surface. Every example is compiled with `TreatWarningsAsErrors=true` alongside `EricksonLopez.Result.Analyzers`, `EricksonLopez.Result.Serialization.Generators`, and `EricksonLopez.Result.DomainErrors.Generators`.

---

## Pedagogical Structure & Complexity Levels

The showcase is organized across **12 progressive levels (`Level 00` through `Level 11`)**, transitioning from foundational philosophy to full enterprise architecture and comprehensive public API verification:

| Level | Topic | Dimension Covered | Executable Showcase Entrypoint |
|---|---|---|---|
| **[Level 00 — Conceptual](level-00-conceptual.md)** | Architectural Philosophy | Railway-Oriented Programming, Zero-Alloc guarantees, tradeoffs, and peer benchmarks | `Levels/Level00_Conceptual.cs` |
| **[Level 01 — Quick Start](level-01-quickstart.md)** | Core Primitives & Quick Start | Minimal setup, `Result`, `Result<T>`, pattern matching, safe unwrapping | `Levels/Level01_QuickStart.cs` |
| **[Level 02 — Complete Configuration](level-02-complete-configuration.md)** | Full Diagnostics & Builders | `ErrorBuilder`, `ErrorType`, `ErrorSeverity`, `ErrorRetryability`, metadata, correlation | `Levels/Level02_Configuration.cs` |
| **[Level 03 — Real-World Use Cases](level-03-real-world-usecases.md)** | Domain Business Scenarios | User registration, payment processing, inventory reservation, `Result<T, E>`, `Maybe<T>` | `Levels/Level03_RealWorldUseCases.cs` |
| **[Level 04 — Advanced Integration](level-04-advanced-integration.md)** | Functional Composition | `Bind`, `Ensure`, `Combine`, `Merge`, `ValidateAll`, LINQ query comprehensions | `Levels/Level04_AdvancedIntegration.cs` |
| **[Level 05 — Processing](level-05-processing.md)** | Asynchronous & Background Work | `Task<Result>`, `ValueTask<Result>`, `TryAsync`, cooperative `CancellationToken` | `Levels/Level05_Processing.cs` |
| **[Level 06 — Error Handling](level-06-error-handling.md)** | Resilient Error Recovery | `Recover`, `MapError`, `MapFailure`, transient vs permanent classification | `Levels/Level06_ErrorHandling.cs` |
| **[Level 07 — Scalability](level-07-scalability.md)** | Extreme High-Throughput | Zero-allocation `TState` state passing, `in Result<T>` ref semantics, Native AOT | `Levels/Level07_Scalability.cs` |
| **[Level 08 — Customization](level-08-customization.md)** | Extensibility & Customization | `IResultOutcome`, `ErrorEqualityComparer.Default`/`Strict`, custom error factories | `Levels/Level08_Customization.cs` |
| **[Level 09 — Extensions](level-09-extensions.md)** | Serialization, OTel & gRPC | `System.Text.Json` source generation, OpenTelemetry `Activity`/`Meter`, gRPC mapping | `Levels/Level09_Extensions.cs` |
| **[Level 10 — Enterprise Architecture](level-10-enterprise-architecture.md)** | Distributed & Web Adapters | ASP.NET Core RFC 9457, OpenAPI, FluentValidation, MediatR, Polly, EF Core, MassTransit, Dapr | `Levels/Level10_EnterpriseArchitecture.cs` |
| **[Level 11 — Comprehensive API Coverage](level-11-comprehensive-api-coverage.md)** | Full Public API Verification | Exhaustive end-to-end execution across all 34 example modules and observability APIs | `Levels/Level11_ComprehensiveApiCoverage.cs` |

---

## Reference Artifacts

- **[Public API Inventory](api-inventory.md)** — Complete 9-column AST inventory across all 20 `src/` projects.
- **[Functional Map & Invariants](functional-map.md)** — 5 formal invariant axes, Archetype I 6-stage lifecycle, and Mermaid 12 diagrams.

---

## Running the Showcase Locally

```bash
dotnet run --project samples/EricksonLopez.Result.Showcase/EricksonLopez.Result.Showcase.csproj -- --all
```
