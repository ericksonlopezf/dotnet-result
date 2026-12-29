# EricksonLopez.Result

Struct-based, zero-allocation Result Pattern and Railway-Oriented Programming libraries for .NET 10.

[![CI](https://img.shields.io/github/actions/workflow/status/ericksonlopezf/dotnet-result/ci.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI)](https://github.com/ericksonlopezf/dotnet-result/actions)
[![Coverage](https://img.shields.io/codecov/c/github/ericksonlopezf/dotnet-result?style=for-the-badge&logo=codecov&logoColor=white)](https://codecov.io/gh/ericksonlopezf/dotnet-result)
[![Quality Gate](https://img.shields.io/sonar/quality_gate/ericksonlopezf_dotnet-result?server=https%3A%2F%2Fsonarcloud.io&style=for-the-badge&logo=sonarcloud&logoColor=white)](https://sonarcloud.io/summary/new_code?id=ericksonlopezf_dotnet-result)
[![Mutation Score](https://img.shields.io/badge/Mutation_Score-%E2%89%A599%25-brightgreen?style=for-the-badge&logo=stryker&logoColor=white)](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/mutation-score.md)
[![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result?style=for-the-badge&logo=nuget&logoColor=white&color=512BD4)](https://www.nuget.org/packages/EricksonLopez.Result)
[![NuGet Downloads](https://img.shields.io/nuget/dt/EricksonLopez.Result?style=for-the-badge&logo=nuget&logoColor=white&color=004880)](https://www.nuget.org/packages/EricksonLopez.Result)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=for-the-badge)](https://github.com/ericksonlopezf/dotnet-result/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET_10_LTS-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![NativeAOT](https://img.shields.io/badge/NativeAOT-Compatible-brightgreen?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot)

---

**EricksonLopez.Result** is a struct-based **Result Pattern** and Railway-Oriented Programming library suite for `.NET 10.0 LTS` (with `.NET Standard 2.0` targets for Roslyn Analyzers and Source Generators). It replaces exception-driven control flow on expected failure paths with `readonly record struct` outcomes, a structured domain error taxonomy, RFC 9457 HTTP ProblemDetails mapping, OpenTelemetry tracing, NativeAOT trimming compatibility, compile-time Roslyn analyzers, and test assertion extensions.

---

## Table of Contents

- [What Problem It Solves](#-what-problem-it-solves)
- [Key Features](#-key-features)
- [Ecosystem](#-ecosystem)
- [Documentation](#-documentation)
  - [Step-by-Step Interactive Showcase (Levels 00 to 11)](#-step-by-step-interactive-showcase-levels-00-to-11)
  - [Technical Reference & Architecture Guides](#-technical-reference--architecture-guides)
- [Installation](#-installation)
- [Quick Start](#-quick-start)
  - [1. Core Result & Domain Errors](#1-core-result--domain-errors)
  - [2. Monadic Pipeline (Railway-Oriented)](#2-monadic-pipeline-railway-oriented)
  - [3. Zero-Allocation TState Pattern](#3-zero-allocation-tstate-pattern)
  - [4. Pattern Matching & Safe Unwrapping](#4-pattern-matching--safe-unwrapping)
  - [5. Compound Validation](#5-compound-validation)
  - [6. LINQ Query Syntax](#6-linq-query-syntax)
  - [7. Well-Known Error Sentinels](#7-well-known-error-sentinels)
- [Core Use Cases](#-core-use-cases)
  - [Use Case 1: Clean Architecture Application Services / CQRS](#use-case-1-clean-architecture-application-services--cqrs)
  - [Use Case 2: Multi-Step Domain Workflow with Short-Circuiting](#use-case-2-multi-step-domain-workflow-with-short-circuiting)
  - [Use Case 3: Compound Form & Entity Validation](#use-case-3-compound-form--entity-validation)
  - [Use Case 4: Repository Querying with Maybe\<T\>](#use-case-4-repository-querying-with-maybet)
  - [Use Case 5: Compile-Time Strongly-Typed Domain Error Hierarchies](#use-case-5-compile-time-strongly-typed-domain-error-hierarchies)
  - [Use Case 6: Async Compound Validation with ValidateAllAsync](#use-case-6-async-compound-validation-with-validateallasync)
- [Configuration & Integrations](#-configuration--integrations)
  - [ASP.NET Core & RFC 9457 ProblemDetails](#aspnet-core--rfc-9457-problemdetails)
  - [OpenAPI Metadata Extensions](#openapi-metadata-extensions)
  - [OpenTelemetry Tracing & Metrics](#opentelemetry-tracing--metrics)
  - [JSON Serialization & NativeAOT](#json-serialization--nativeaot)
  - [FluentValidation Integration](#fluentvalidation-integration)
  - [MediatR Pipeline Behavior](#mediatr-pipeline-behavior)
  - [Roslyn Diagnostic Analyzers](#roslyn-diagnostic-analyzers)
- [Testing & Quality](#-testing--quality)
  - [Fluent Assertions API](#fluent-assertions-api)
  - [Test Framework Adapters](#test-framework-adapters)
  - [ValueTask & Async Deadlock Avoidance](#valuetask--async-deadlock-avoidance)
  - [Mutation Testing & Quality Gates](#mutation-testing--quality-gates)
- [Performance Benchmarks](#-performance-benchmarks)
  - [Result Construction Benchmark](#result-construction-benchmark)
  - [Pipeline Operations Benchmark](#pipeline-operations-benchmark)
- [Compatibility & Technical Matrix](#-compatibility--technical-matrix)
  - [Framework & NativeAOT Support](#framework--nativeaot-support)
  - [HTTP Status Code Mapping Matrix](#http-status-code-mapping-matrix)
- [Architecture & Design Principles](#-architecture--design-principles)
  - [Railway-Oriented Programming (ROP) Flow](#railway-oriented-programming-rop-flow)
  - [Struct Memory Layout & State Lifecycle](#struct-memory-layout--state-lifecycle)
  - [Architectural Boundaries & Non-Goals](#architectural-boundaries--non-goals)
- [Best Practices & Anti-Patterns](#-best-practices--anti-patterns)
  - [Recommended vs Avoid](#recommended-vs-avoid)
- [Troubleshooting & Common Pitfalls](#-troubleshooting--common-pitfalls)
- [Part of the EricksonLopez Ecosystem](#-part-of-the-ericksonlopez-ecosystem)
- [Contributing](#-contributing)
- [License](#-license)

---

## 🎯 What Problem It Solves

In enterprise .NET applications, managing business rule violations, input validation failures, and asynchronous workflows using traditional patterns introduces critical architectural and performance drawbacks:

1. **The Hidden Cost of Exceptions for Control Flow:**
   Throwing exceptions for expected domain outcomes (e.g., `UserNotFoundException`, `ValidationException`) causes severe latency penalties due to stack trace captures, thread context switches, and GC heap allocations. It also creates hidden control flow pathways that bypass type signatures.

2. **Primitive Obsession & Loss of Context:**
   Returning primitive flags (`bool`, `null`, or tuple pairs) strips away domain diagnostics: error codes, severity levels, retryability hints, localized message keys, and distributed tracing IDs.

3. **Allocation Overhead in Existing Result Libraries:**
   Many third-party Result libraries rely on heap-allocated `class` wrappers, box value types during pipeline operations, allocate compiler closure objects on every lambda execution, or fail when compiled under NativeAOT and trimming.

### How `EricksonLopez.Result` Solves This

- **Zero-Allocation Happy-Path Execution:** Core `Result` and `Result<TValue>` are `readonly struct` value types — generating **0 bytes of heap allocation** on success (`IsSuccess`) paths (while failure paths allocate a single immutable `Error` descriptor or reuse static sentinel `Error` instances).
- **Closure-Free Monadic Pipelines:** Every combinator (`Map`, `Bind`, `Ensure`, `Tap`, `Match`, `Recover`) includes `TState` overloads to completely eliminate lambda closure allocations.
- **Rich Domain Error Taxonomy:** Sealed `Error` class encapsulates `ErrorType`, `ErrorSeverity`, `ErrorRetryability`, ambient `TraceId` capture (`Activity.Current?.TraceId.ToHexString()`, zero allocation when no `Activity` is active or via `Error.Sentinel(...)`), and localized resource keys (`DescriptionKey`).
- **Framework Integrations:** Native mapping to ASP.NET Core RFC 9457 ProblemDetails, OpenTelemetry `ActivitySource` tracing, System.Text.Json source generation, and Roslyn compile-time analyzers.

---

## ⚡ Key Features

- 🚀 **Zero-Allocation Happy-Path Envelope**: Core `Result` and `Result<TValue>` are `readonly struct` value types — zero heap allocation for success results (and zero additional allocation when returning cached static `Error` sentinels).
- ⚡ **Closure-Free `TState` Pipeline**: All monadic operators (`Map`, `Bind`, `TapOnSuccess`, `TapOnFailure`, `Match`, `Execute`, `Ensure`, `Recover`) offer `TState` overloads to completely eliminate lambda closure allocations in hot execution paths.
- 🔒 **Rich Enterprise Error Taxonomy**: Sealed `Error` class featuring `ErrorType`, `ErrorSeverity`, `ErrorRetryability`, ambient `TraceId` capture (`Activity.Current`), `CorrelationId`, localized keys (`DescriptionKey` - see [i18n guide](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/internationalization.md)), and immutable `Metadata`.
- 🧩 **Span-Based `Result.Combine` & `Result.ValidateAll`**: Aggregates multiple validation failures or typed tuple results using `ArrayPool<Error>` to eliminate temporary array allocations.
- 🌐 **ASP.NET Core RFC 9457 Integration**: Automatic mapping of `Result` to HTTP responses (`200 OK`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict`, `503 Unavailable`, `500 Server Error`).
- 📊 **First-Class OpenTelemetry**: BCL-only ambient trace capture (`Error.TraceId`) and optional `ActivitySource` metrics counters via `EricksonLopez.Result.OpenTelemetry`.
- ⚡ **NativeAOT & Trimming Safe**: Designed with zero reflection in hot paths, featuring source-generated `JsonSerializerContext` definitions (`IsAotCompatible=true`).
- 🛡️ **Bundled Roslyn Diagnostic Analyzers**: 14+ compile-time diagnostic rules (`RESULT001`, `RESULT003`–`RESULT010`, `RESULT012`–`RESULT014`, `RESULT_OTEL_001` bundled with core; `RESULT_GEN_001` with `EricksonLopez.Result.Serialization`) preventing performance degradation, uninitialized structs, and sensitive data leakage.
- 🧪 **Fluent Test Assertions**: Declarative assertion API for unit testing with standard test frameworks (xUnit, NUnit, MSTest). Fully supports asynchronous `ValueTask` validation avoiding testing framework deadlocks.

---

## 📦 Ecosystem

| Package | Version | Description |
|---|---|---|
| [`EricksonLopez.Result`](https://www.nuget.org/packages/EricksonLopez.Result) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result) | Core struct-based `Result`, `Error` domain model, monadic pipeline, cumulative `ValidateAll`, LINQ support, and bundled Roslyn analyzers |
| [`EricksonLopez.Result.Generic`](https://www.nuget.org/packages/EricksonLopez.Result.Generic) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Generic?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Generic) | Strongly-typed `Result<TValue, TError>` with compile-time error types for strict domain model pipelines |
| [`EricksonLopez.Result.Maybe`](https://www.nuget.org/packages/EricksonLopez.Result.Maybe) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Maybe?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Maybe) | Struct-based `Maybe<T>` option type for DDD repositories and query layers with direct `Result` interop |
| [`EricksonLopez.Result.AspNetCore`](https://www.nuget.org/packages/EricksonLopez.Result.AspNetCore) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.AspNetCore?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.AspNetCore) | ASP.NET Core Minimal APIs filter & RFC 9457 ProblemDetails HTTP response mapper |
| [`EricksonLopez.Result.OpenApi`](https://www.nuget.org/packages/EricksonLopez.Result.OpenApi) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.OpenApi?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.OpenApi) | Minimal API OpenAPI metadata extensions (`ProducesResult<T>()`) for automated schema documentation |
| [`EricksonLopez.Result.OpenTelemetry`](https://www.nuget.org/packages/EricksonLopez.Result.OpenTelemetry) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.OpenTelemetry?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.OpenTelemetry) | OpenTelemetry `ActivitySource` tracing integration and `System.Diagnostics.Metrics` counters (BCL-only) |
| [`EricksonLopez.Result.Serialization`](https://www.nuget.org/packages/EricksonLopez.Result.Serialization) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Serialization?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Serialization) | `System.Text.Json` custom converters and NativeAOT trim-safe `JsonSerializerContext` |
| [`EricksonLopez.Result.Serialization.Generators`](https://www.nuget.org/packages/EricksonLopez.Result.Serialization.Generators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Serialization.Generators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Serialization.Generators) | Roslyn source generator for AOT-compatible `Result<T>` JSON serialization |
| [`EricksonLopez.Result.DomainErrors.Generators`](https://www.nuget.org/packages/EricksonLopez.Result.DomainErrors.Generators) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.DomainErrors.Generators?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.DomainErrors.Generators) | Roslyn incremental source generator for strongly-typed domain error classes from `*.errors.json` |
| [`EricksonLopez.Result.FluentValidation`](https://www.nuget.org/packages/EricksonLopez.Result.FluentValidation) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.FluentValidation?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.FluentValidation) | FluentValidation integration — converts `ValidationResult` to structured `Result` failures |
| [`EricksonLopez.Result.MediatR`](https://www.nuget.org/packages/EricksonLopez.Result.MediatR) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.MediatR?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.MediatR) | MediatR pipeline behavior — catches unhandled exceptions and wraps them as `Result` failures |
| [`EricksonLopez.Result.EntityFrameworkCore`](https://www.nuget.org/packages/EricksonLopez.Result.EntityFrameworkCore) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.EntityFrameworkCore?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.EntityFrameworkCore) | Entity Framework Core integration — exception-safe `SaveChangesAsyncToResult`, query extensions, and concurrency mapping |
| [`EricksonLopez.Result.Polly`](https://www.nuget.org/packages/EricksonLopez.Result.Polly) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Polly?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Polly) | Polly v8 resilience pipelines with Result-aware retry strategies (`AddResultRetry`) and predicate filtering |
| [`EricksonLopez.Result.MassTransit`](https://www.nuget.org/packages/EricksonLopez.Result.MassTransit) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.MassTransit?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.MassTransit) | MassTransit consumer filters — wraps consumer faults and responses into structured Result contracts |
| [`EricksonLopez.Result.Dapr`](https://www.nuget.org/packages/EricksonLopez.Result.Dapr) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Dapr?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Dapr) | Dapr distributed state & pub/sub bindings — maps state store ETags, state operations, and pub/sub events to Result envelopes |
| [`EricksonLopez.Result.Grpc`](https://www.nuget.org/packages/EricksonLopez.Result.Grpc) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Grpc?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Grpc) | gRPC server interceptor & client extensions — maps domain `Error` failures to canonical `RpcException` with metadata trailers |
| [`EricksonLopez.Result.Testing`](https://www.nuget.org/packages/EricksonLopez.Result.Testing) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Testing?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Testing) | Framework-agnostic fluent testing assertion library (`ShouldBeSuccess()`, `ShouldHaveError()`) |
| [`EricksonLopez.Result.Testing.XUnit`](https://www.nuget.org/packages/EricksonLopez.Result.Testing.XUnit) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Testing.XUnit?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Testing.XUnit) | xUnit-specific test helpers — assertion failures surface as `XunitException` |
| [`EricksonLopez.Result.Testing.NUnit`](https://www.nuget.org/packages/EricksonLopez.Result.Testing.NUnit) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Testing.NUnit?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Testing.NUnit) | NUnit-specific test helpers — assertion failures surface as `AssertionException` |
| [`EricksonLopez.Result.Analyzers`](https://www.nuget.org/packages/EricksonLopez.Result.Analyzers) | [![NuGet](https://img.shields.io/nuget/v/EricksonLopez.Result.Analyzers?style=flat-square)](https://www.nuget.org/packages/EricksonLopez.Result.Analyzers) | Roslyn analyzers & code fixes (RESULT001–RESULT014) — bundled with Core, also available standalone |

---

## 📚 Documentation

> 🌐 **Official Documentation Hub:** [https://github.com/ericksonlopezf/dotnet-result/tree/main/docs](https://github.com/ericksonlopezf/dotnet-result/tree/main/docs) | **Portal:** [Library Landing](https://ericksonlopez.dev/libraries/result/) · [Conceptual Docs](https://ericksonlopez.dev/docs/result/) · [API Reference](https://ericksonlopez.dev/api-reference/result/)

### 🎓 Step-by-Step Interactive Showcase (Levels 00 to 11)

| Level | Topic | Description |
|---|---|---|
| [**Level 00**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-00-conceptual.md) | **Architecture & Philosophy** | Railway-Oriented Programming (ROP), zero-allocation guarantees, and competitive peer benchmarks |
| [**Level 01**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-01-quickstart.md) | **Getting Started & Primitives** | Basic `Result` and `Result<T>` creation, DI configuration, and safe value unwrapping |
| [**Level 02**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-02-complete-configuration.md) | **Domain Modeling & ErrorBuilder** | Rich error taxonomy, severity, retryability, metadata, and copy-on-write `ErrorBuilder` |
| [**Level 03**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-03-real-world-usecases.md) | **Real-World Use Cases** | User registration, payment processing, inventory reservation, and strongly-typed `Result<T, E>` |
| [**Level 04**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-04-advanced-integration.md) | **Functional Composition & LINQ** | Monadic chaining, heterogeneous `Result.Combine`, guards with `Merge`, `ValidateAll`, and LINQ |
| [**Level 05**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-05-processing.md) | **Asynchronous & Background Work** | `Task<Result>`, `ValueTask<Result>`, `TryAsync`, cooperative `CancellationToken`, and batching |
| [**Level 06**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-06-error-handling.md) | **Resilient Error Recovery** | `Recover`, `MapError`, `MapFailure`, transient vs permanent classification, and dead-letter queues |
| [**Level 07**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-07-scalability.md) | **Extreme High-Throughput** | Zero-allocation `TState` state passing, `in Result<T>` ref semantics, and Native AOT certification |
| [**Level 08**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-08-customization.md) | **Customization & Polymorphism** | `IResultOutcome` interface, `ErrorEqualityComparer.Default`/`Strict`, and custom error factories |
| [**Level 09**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-09-extensions.md) | **Official Ecosystem Integrations** | ASP.NET Core, OpenAPI, FluentValidation, MediatR, EF Core, Polly, MassTransit, OpenTelemetry, Dapr, and gRPC |
| [**Level 10**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-10-enterprise-architecture.md) | **Enterprise Architecture** | Clean Architecture, DDD aggregates, CQRS handlers, RFC 9457 ProblemDetails, and W3C tracing |
| [**Level 11**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/level-11-comprehensive-api-coverage.md) | **Comprehensive API Coverage** | Exhaustive end-to-end execution across all 34 showcase modules and ecosystem adapters |

### 📖 Technical Reference & Architecture Guides

- [**Interactive Showcase Hub**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/readme.md) — Master progressive showcase guide indexing all 12 levels (`00`–`11`) and 34 runnable sample modules.
- [**Public API Inventory**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/api-inventory.md) — 9-column AST-extracted contract inventory across all 20 packages.
- [**API Reference (Microsoft Learn Style)**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/api-reference.md) — Exhaustive method signatures, parameters, returns, and complexity specifications.
- [**Functional Map & Component Architecture**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/showcase/functional-map.md) — 5 formal invariant axes, Archetype I transitions, and Mermaid 12 architecture maps.
- [**Frequently Asked Questions (FAQ)**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/faq.md) — Architectural rationale, zero-allocation mechanics, and common questions.
- [**Troubleshooting & Diagnostics**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/troubleshooting.md) — Remediation steps for Roslyn analyzers RESULT001–RESULT014, runtime gotchas, and tracing setup.
- [**Cookbook & Recipes**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/cookbook.md) — 28 copy-pasteable enterprise recipes for ASP.NET Core, EF Core, MassTransit, Polly, OpenTelemetry, Dapr, gRPC, testing, and LINQ syntax.
- [**Architecture & Invariants**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/architecture.md) — Complete architectural blueprint, memory layouts, and domain boundaries.
- [**Architectural Decision Records (ADRs)**](https://github.com/ericksonlopezf/dotnet-result/tree/main/docs/adr) — 27 ADRs (ADR-001–ADR-027) plus 2 rejected proposals documenting design rationale.
- [**Technical Audit**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/audit.md) — Comprehensive technical audit, guarantees, and verification.
- [**Competitive Audit**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/competitive-audit.md) — In-depth market comparison vs CSharpFunctionalExtensions, FluentResults, ErrorOr, OneOf, etc.
- [**Feature Catalog & Specs**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/features.md) — Exhaustive specification of all core types, monads, and extensions.
- [**Features & Compatibility Matrix**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/features-matrix.md) — Target framework matrix, diagnostics, and HTTP status codes.
- [**Testing & Quality Audit**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/quality-audit.md) — Verification topology, fast-path/slow-path testing, and mutation metrics.
- [**Best Practices Guide**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/best-practices.md) — Recommended production patterns for microservices and domain logic.
- [**Anti-Patterns Guide**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/anti-patterns.md) — Unsafe patterns, state bugs, and pitfalls to avoid.
- [**Roslyn Analyzers Reference**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/analyzers.md) — Detailed specifications and remediation steps for diagnostic rules RESULT001–RESULT014.
- [**Internationalization (i18n)**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/internationalization.md) — Multi-language localized error messages using `DescriptionKey`.
- [**Migration Guide**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/migration-guide.md) — Step-by-step guide for migrating from raw exceptions, FluentResults, or ErrorOr.
- [**v4.0.0 Upgrade & Migration Guide**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/migration-v4.md) — Breaking changes and upgrade path from `v3.0.0` to `v4.0.0`.
- [**Package Reference**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/package-reference.md) — Full dependency graph and per-package metadata for all 20 NuGet packages.
- [**CI/CD & Build Pipeline**](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/cicd.md) — GitHub Actions workflows, automated releases, and supply chain security.

---

## 📥 Installation

Install the required packages using the .NET CLI:

### 1. Core Package (Required)

```bash
# Core package includes struct-based Result, Error taxonomy, and bundled Roslyn Analyzers
dotnet add package EricksonLopez.Result
```

### 2. Optional Framework & Integration Packages

```bash
# Strongly-typed error pipeline (Result<TValue, TError>)
dotnet add package EricksonLopez.Result.Generic

# Option monad for domain queries (Maybe<T>)
dotnet add package EricksonLopez.Result.Maybe

# ASP.NET Core RFC 9457 ProblemDetails & Minimal API Filters
dotnet add package EricksonLopez.Result.AspNetCore

# Minimal API OpenAPI metadata extensions (ProducesResult<T>)
dotnet add package EricksonLopez.Result.OpenApi

# OpenTelemetry Activity tracing & BCL Metrics counters
dotnet add package EricksonLopez.Result.OpenTelemetry

# System.Text.Json converters & NativeAOT trimming support (bundles Serialization.Generators)
dotnet add package EricksonLopez.Result.Serialization

# Standalone Roslyn source generators & analyzers (optional — Analyzers is bundled in Core; Serialization.Generators in Serialization)
dotnet add package EricksonLopez.Result.Serialization.Generators
dotnet add package EricksonLopez.Result.DomainErrors.Generators
dotnet add package EricksonLopez.Result.Analyzers

# FluentValidation validation result mapping
dotnet add package EricksonLopez.Result.FluentValidation

# MediatR pipeline exception-handling behavior
dotnet add package EricksonLopez.Result.MediatR

# Entity Framework Core resilient operations & query extensions
dotnet add package EricksonLopez.Result.EntityFrameworkCore

# Polly v8 resilience pipeline integration with Result retries
dotnet add package EricksonLopez.Result.Polly

# MassTransit ResultFault contract & consume filter
dotnet add package EricksonLopez.Result.MassTransit

# Dapr distributed state store & pub/sub bindings
dotnet add package EricksonLopez.Result.Dapr

# gRPC server interceptor & status code mapping
dotnet add package EricksonLopez.Result.Grpc
```

### 3. Testing & Assertion Packages

```bash
# Framework-agnostic fluent testing assertions
dotnet add package EricksonLopez.Result.Testing

# xUnit-specific assertion helpers (surfaces XunitException)
dotnet add package EricksonLopez.Result.Testing.XUnit

# NUnit-specific assertion helpers (surfaces AssertionException)
dotnet add package EricksonLopez.Result.Testing.NUnit
```

---

## 🚀 Quick Start

### 1. Core Result & Domain Errors

Define rich domain errors using semantic factory methods and return `Result<T>` instead of throwing exceptions:

```csharp
using EricksonLopez.Result;

public static class UserErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("User.NotFound", $"User with ID '{id}' was not found.");

    public static readonly Error InvalidEmail =
        Error.Sentinel("User.InvalidEmail", "The email format is invalid.", ErrorType.Validation, ErrorSeverity.Warning);

    public static readonly Error Suspended =
        Error.Sentinel("User.Suspended", "User account has been suspended.", ErrorType.Forbidden, ErrorSeverity.Error, ErrorRetryability.Permanent);
}

public class UserService
{
    private readonly IUserRepository _repository;

    public UserService(IUserRepository repository) => _repository = repository;

    public Result<User> GetUser(Guid id)
    {
        var user = _repository.Find(id);
        
        return user is null 
            ? UserErrors.NotFound(id) 
            : user; // Implicit conversion to Result<User>.Success(user)
    }
}
```

#### Built-In Semantic Error Factory Methods

The sealed `Error` model provides semantic factory methods tailored for domain-driven design, mapping error types and default severities directly:

| Factory Method | `ErrorType` | Default `ErrorSeverity` | Semantic Role |
|---|---|---|---|
| `Error.Validation(code, desc)` | `Validation` | `Warning` | Input format, boundary validation, or contract violation |
| `Error.NotFound(code, desc)` | `NotFound` | `Warning` | Target resource or aggregate does not exist |
| `Error.Conflict(code, desc)` | `Conflict` | `Warning` | Concurrency state conflict or unique key violation |
| `Error.Unauthorized(code, desc)` | `Unauthorized` | `Error` | Missing or expired authentication credentials |
| `Error.Forbidden(code, desc)` | `Forbidden` | `Error` | Permission denied for authenticated user |
| `Error.Domain(code, desc)` | `Domain` | `Error` | Domain invariant or business rule violation |
| `Error.Business(code, desc)` | `Domain` | `Error` | Business rule violation (semantic alias for `Error.Domain`) |
| `Error.Unavailable(code, desc)` | `Unavailable` | `Error` (Transient) | Transient downstream service or network outage |
| `Error.Infrastructure(code, desc)` | `Infrastructure` | `Error` (Transient) | Database connectivity, disk I/O, or message queue failure |
| `Error.Failure(code, desc)` | `Failure` | `Error` | General unclassified domain or operation failure |
| `Error.Unexpected(code, desc)` | `Unexpected` | `Critical` | Unhandled critical system exception or runtime fault |

### 2. Monadic Pipeline (Railway-Oriented)

Chain synchronous and asynchronous operations with automatic failure short-circuiting:

```csharp
public async Task<Result<OrderDto>> ProcessOrderAsync(
    Guid userId, 
    CreateOrderCommand command, 
    CancellationToken cancellationToken)
{
    return await _userService.GetUserAsync(userId, cancellationToken)
        .Ensure(u => u.IsActive, UserErrors.Suspended, cancellationToken)
        .Bind(u => _orderService.CreateOrderAsync(u, command, cancellationToken))
        .TapOnSuccess(order => _logger.LogInformation("Order {Id} created", order.Id), cancellationToken)
        .TapOnFailure(error => _logger.LogWarning("Order creation failed: {Code}", error.Code), cancellationToken)
        .Map(order => new OrderDto(order.Id, order.TotalAmount), cancellationToken);
}
```

### 3. Zero-Allocation TState Pattern

Standard lambdas capturing local variables allocate compiler display closures on the heap. High-throughput paths can eliminate closure allocations by passing `TState` alongside `static` lambdas:

```csharp
var minPrice = 50.0m;
var maxPrice = 500.0m;

// ❌ Allocates: Captures 'minPrice' and 'maxPrice' in a heap closure object
var result = GetProduct(id)
    .Ensure(p => p.Price >= minPrice && p.Price <= maxPrice, 
            Error.Validation("Price.OutOfRange", "Price out of bounds"));

// ✅ Zero Closure Allocation: State passed via tuple and evaluated in static lambda
var state = (minPrice, maxPrice);
var result = GetProduct(id)
    .Ensure(state, 
            static (s, p) => p.Price >= s.minPrice && p.Price <= s.maxPrice, 
            Error.Validation("Price.OutOfRange", "Price out of bounds"));
```

> [!TIP]
> `TState` overloads are available for all monadic operators: `Map`, `Bind`, `TapOnSuccess`, `TapOnFailure`, `Match`, `Execute`, `Ensure`, and `Recover`.

> [!TIP]
> **Avoid struct copies in synchronous pipelines:** For `Result<T>` where `T` is a large value type (≥ 16 bytes, e.g., `decimal`, `Guid`, large tuples), use the `in`-parameter overloads from `ResultSyncExtensions`. These carry identical names (`Map`, `Bind`, `Ensure`, `Match`, `TryGetValue`, `GetValueOrDefault`) but accept the struct by readonly `in` reference, eliminating the copy on every pipeline call. Call them as normal extension methods — the compiler selects the `in` overload automatically when the receiver is a local variable:
> ```csharp
> Result<decimal> result = GetPrice(productId);
> // Compiler selects ResultSyncExtensions.Map(in result, mapper) — zero struct copy
> var formatted = result.Map(price => price.ToString("C2"));
> ```

### 4. Pattern Matching & Safe Unwrapping

Safely consume results using functional matching, idiomatic `TryGetValue`, or tuple destructuring:

```csharp
// 1. Functional Pattern Matching
string message = result.Match(
    dto => $"Success: Order {dto.Id} processed with total ${dto.TotalAmount}",
    error => $"Error [{error.Code}]: {error.Description}"
);

// 2. Idiomatic TryGetValue Pattern
if (result.TryGetValue(out var orderDto))
{
    Console.WriteLine($"Order ID: {orderDto.Id}");
}

// 3. Tuple Destructuring
var (isSuccess, value, error) = result;
if (isSuccess)
{
    Console.WriteLine($"Processed: {value.Id}");
}
else
{
    Console.WriteLine($"Failed: {error.Description}");
}
```

### 5. Compound Validation

Aggregate multiple validation errors concurrently without throwing or allocating unnecessary intermediate collections:

```csharp
// Declarative rule evaluation with Result.ValidateAll
public Result<Order> ValidateOrder(Order order)
{
    return Result.ValidateAll(
        order,
        static o => o.Items.Count > 0 
            ? Result.Success() 
            : Error.Validation("Order.NoItems", "Order must contain at least one item."),
        static o => o.TotalAmount > 0 
            ? Result.Success() 
            : Error.Validation("Order.InvalidAmount", "Total amount must be greater than zero.")
    );
}

// Imperative accumulation with ErrorBuilder (Note: While ErrorBuilder struct is stack-allocated, its InnerErrors collection uses heap allocation)
public Result<Customer> CreateCustomer(CreateCustomerCommand command)
{
    var innerErrors = new List<Error>();

    if (string.IsNullOrWhiteSpace(command.Name))
        innerErrors.Add(Error.Validation("Customer.NameRequired", "Name is required."));

    if (command.Age < 18)
        innerErrors.Add(Error.Validation("Customer.Underage", "Customer must be at least 18 years old."));

    if (innerErrors.Count > 0)
    {
        return Error.Create("Customer.InvalidPayload", "Customer validation failed.")
            .WithType(ErrorType.Validation)
            .WithInnerErrors(innerErrors)
            .Build();
    }

    return new Customer(command.Name, command.Age);
}
```

### 6. LINQ Query Syntax

`ResultLinqExtensions` enables standard LINQ `from`/`where`/`select` query syntax on `Result<T>` pipelines, forwarding failures automatically:

```csharp
// LINQ select: maps the success value (equivalent to .Map())
Result<string> formatted =
    from order in GetOrder(id)
    select order.Total.ToString("C2");

// LINQ where: filters with a predicate; returns Validation error if false
Result<Order> active =
    from order in GetOrder(id)
    where order.IsActive
    select order;

// LINQ comprehension: monadic chaining via SelectMany (equivalent to .Bind())
Result<InvoiceDto> invoice =
    from order in GetOrder(id)
    from customer in GetCustomer(order.CustomerId)
    select new InvoiceDto(order.Id, customer.Name, order.Total);
```

> [!TIP]
> `ResultLinqExtensions` are available automatically — no extra import needed. The `where` clause produces a `Validation` error with code `"Result.FilteredOut"` when the predicate returns `false`. Use `.Ensure(predicate, error)` for custom error messages.

### 7. Well-Known Error Sentinels

`WellKnownErrors` provides static sentinel `Error` constants used internally by the framework:

| Constant | Code | Usage |
|---|---|---|
| `WellKnownErrors.UninitializedError` | `"Result.Uninitialized"` | Returned by `TryGetError` on uninitialized `default(Result)` |
| `WellKnownErrors.CombinedFailuresCode` | `"Result.CombinedErrors"` | Used by `Result.Combine`/`ValidateAll` when aggregating multiple failures |

> [!NOTE]
> `WellKnownErrors.UninitializedError` is an `Error` instance with `ErrorType.Unexpected`, `ErrorSeverity.Critical`, and `ErrorRetryability.NotApplicable`. It is created via `Error.CreateSentinel()` which bypasses `Activity.Current` capture at static initialization time, ensuring `TraceId` is always `null`. `CombinedFailuresCode` is a `const string` — not an `Error` instance.

---

## 💡 Core Use Cases

### Use Case 1: Clean Architecture Application Services / CQRS

Encapsulate application business workflows where command and query handlers return domain outcomes with explicit status codes:

```csharp
using EricksonLopez.Mediator;
using EricksonLopez.Result;

public class ConfirmPaymentCommandHandler : ICommandHandler<ConfirmPaymentCommand, Result<PaymentConfirmationDto>>
{
    private readonly IPaymentGateway _gateway;
    private readonly IOrderRepository _orders;

    public ConfirmPaymentCommandHandler(IPaymentGateway gateway, IOrderRepository orders)
    {
        _gateway = gateway;
        _orders = orders;
    }

    public async ValueTask<Result<PaymentConfirmationDto>> Handle(
        ConfirmPaymentCommand command, 
        CancellationToken cancellationToken)
    {
        return await _orders.GetByIdAsync(command.OrderId, cancellationToken)
            .Ensure(o => o.Status == OrderStatus.PendingPayment, 
                    Error.Conflict("Order.InvalidState", "Order is not pending payment."))
            .Bind(o => _gateway.ChargeAsync(o, command.PaymentMethod, cancellationToken))
            .Map(receipt => new PaymentConfirmationDto(receipt.TransactionId, receipt.AmountPaid));
    }
}
```

### Use Case 2: Multi-Step Domain Workflow with Short-Circuiting

Coordinate multiple operations where failure in any intermediate step immediately aborts downstream execution without extra indentation:

```csharp
public async Task<Result<SubscriptionDto>> ActivateSubscriptionAsync(
    Guid accountId, 
    string planCode, 
    CancellationToken cancellationToken)
{
    return await _accountService.GetAccountAsync(accountId, cancellationToken)
        .Ensure(a => a.IsVerified, Error.Forbidden("Account.Unverified", "Account email must be verified."), cancellationToken)
        .Bind(a => _billingService.ValidatePaymentMethodAsync(a.Id, cancellationToken), cancellationToken)
        .Bind(_ => _planCatalog.GetPlanByCodeAsync(planCode, cancellationToken), cancellationToken)
        .Bind(plan => _subscriptionService.ProvisionAsync(accountId, plan, cancellationToken), cancellationToken)
        .TapOnSuccess(sub => _eventBus.PublishAsync(new SubscriptionActivatedEvent(sub.Id), cancellationToken), cancellationToken)
        .Map(sub => new SubscriptionDto(sub.Id, sub.ExpiresAt), cancellationToken);
}
```

### Use Case 3: Compound Form & Entity Validation

Collect all field validation issues simultaneously and return a single aggregated ProblemDetails response:

```csharp
public Result<UserProfile> UpdateProfile(UpdateProfileCommand command)
{
    return Result.ValidateAll(
        command,
        static c => !string.IsNullOrWhiteSpace(c.DisplayName) 
            ? Result.Success() 
            : Error.Validation("Profile.DisplayNameRequired", "Display name is required."),
        static c => c.BirthDate < DateOnly.FromDateTime(DateTime.UtcNow) 
            ? Result.Success() 
            : Error.Validation("Profile.InvalidBirthDate", "Birth date must be in the past."),
        static c => c.Bio?.Length <= 500 
            ? Result.Success() 
            : Error.Validation("Profile.BioTooLong", "Bio cannot exceed 500 characters.")
    ).Map(c => new UserProfile(c.DisplayName, c.BirthDate, c.Bio));
}
```

### Use Case 4: Repository Querying with `Maybe<T>`

Express optional domain entities without relying on null references or nullable annotations:

```csharp
using EricksonLopez.Result.Maybe;

// Direct conversion to Result when absence constitutes a domain failure:
static async Task HandleCustomerLookupAsync(ICustomerRepository customerRepository, CancellationToken ct)
{
    Maybe<Customer> maybeCustomer = await customerRepository.FindByTaxIdAsync("TAX-12345", ct);
    Result<Customer> result = maybeCustomer.ToResult(Error.NotFound("Customer.NotFound", "Customer not found."));
}

public class CustomerRepository : ICustomerRepository
{
    public async Task<Maybe<Customer>> FindByTaxIdAsync(string taxId, CancellationToken ct)
    {
        Customer? entity = await _dbContext.Customers.FirstOrDefaultAsync(c => c.TaxId == taxId, ct);
        return Maybe.From(entity);
    }
}
```

### Use Case 5: Compile-Time Strongly-Typed Domain Error Hierarchies

Enforce exhaustive compile-time error handling with `Result<TValue, TError>`:

```csharp
using EricksonLopez.Result.Generic;

public sealed class OrderCheckoutService(IInventory inventory, IPaymentGateway payment)
{
    public Result<Order, OrderProcessingError> PlaceOrder(OrderRequest request)
    {
        if (!inventory.HasStock(request.Sku))
            return new InventoryUnavailable(request.Sku);

        if (!payment.Charge(request.Payment))
            return new CardDeclined("Insufficient balance");

        return new Order(request.Sku, request.Quantity);
    }
}

public abstract record OrderProcessingError;
public sealed record InventoryUnavailable(string Sku) : OrderProcessingError;
public sealed record CardDeclined(string Reason) : OrderProcessingError;
```

---

### Use Case 6: Async Compound Validation with `ValidateAllAsync`

When validation rules require async I/O (e.g., database lookups, external API calls), use `Result.ValidateAllAsync` to evaluate all rules sequentially and aggregate all failures into a single compound error:

```csharp
public async Task<Result<Order>> CreateOrderAsync(CreateOrderCommand command, CancellationToken ct)
{
    // Evaluates ALL validators — does not short-circuit on first failure.
    // Passes cancellationToken to each validator individually.
    Result validationResult = await Result.ValidateAllAsync(
        new List<Func<CancellationToken, Task<Result>>>
        {
            async token => await _customerRepo.ExistsAsync(command.CustomerId, token)
                ? Result.Success()
                : Error.NotFound("Customer.NotFound", $"Customer '{command.CustomerId}' not found."),

            async token => await _inventoryService.HasStockAsync(command.Sku, command.Quantity, token)
                ? Result.Success()
                : Error.Conflict("Order.InsufficientStock", $"Insufficient stock for SKU '{command.Sku}'."),

            async token => await _paymentService.ValidateMethodAsync(command.PaymentMethodId, token)
                ? Result.Success()
                : Error.Validation("Payment.InvalidMethod", "Payment method is invalid or expired.")
        },
        cancellationToken: ct);

    if (validationResult.IsFailure)
        return validationResult.Error; // compound error with all InnerErrors populated

    return await _orderService.CreateAsync(command, ct);
}
```

> **`ValueTask` overload**: Use `ValidateAllAsync(IReadOnlyList<Func<CancellationToken, ValueTask<Result>>>, CancellationToken)` when validators return `ValueTask<Result>` to avoid unnecessary task boxing overhead.
>
> **Value-preserving overloads**: `ValidateAllAsync<T>(T value, validators, ct)` validates the value against all rules and returns `Task<Result<T>>` (or `ValueTask<Result<T>>`), preserving the value if all validators pass.

---

## 🔌 Configuration & Integrations

### ASP.NET Core & RFC 9457 ProblemDetails

`EricksonLopez.Result.AspNetCore` maps `Result` and `Result<T>` directly to HTTP responses according to RFC 9457 (ProblemDetails).

```csharp
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Direct ToHttpResult() (Zero boxing, full OpenAPI metadata)
app.MapGet("/users/{id:guid}", (Guid id, UserService userService) =>
{
    return userService.GetUser(id).ToHttpResult();
});

// Automatic Minimal API Endpoint Filter unwrapping Result responses
app.MapPost("/orders", (CreateOrderCommand command, OrderService orderService) =>
{
    return orderService.CreateOrder(command); // Returns Result<OrderDto>
})
.AddResultEndpointFilter()
.ProducesResult<OrderDto>(StatusCodes.Status200OK);

app.Run();
```

#### Security Configuration for Problem Details

Configure environment guards to avoid leaking internal exception messages in production:

```csharp
builder.Services.Configure<ResultHttpOptions>(options =>
{
    // Descriptions are included only in Development environments (Enforced by RESULT009)
    options.IncludeDescription = builder.Environment.IsDevelopment();
    options.TypeUriBase = "https://api.ericksonlopez.dev/errors/";
});
```

### OpenAPI Metadata Extensions

`EricksonLopez.Result.OpenApi` provides metadata extensions to document all possible HTTP status codes and response schemas:

```csharp
app.MapPost("/api/v1/payments", (PaymentRequest request, IPaymentService svc) => svc.Pay(request))
   .AddResultEndpointFilter()
   .ProducesResult<PaymentReceiptDto>(StatusCodes.Status200OK);
```

### OpenTelemetry Tracing & Metrics

`EricksonLopez.Result.OpenTelemetry` automatically enriches active OpenTelemetry `Activity` spans and tracks real-time BCL metrics counters:

```csharp
using EricksonLopez.Result.OpenTelemetry;

public async Task<Result<PaymentReceipt>> ExecutePaymentAsync(PaymentRequest request)
{
    using var activity = MyActivitySource.StartActivity("ExecutePayment");
    
    var result = await _paymentGateway.ProcessAsync(request);

    // Records error status, error code, type, severity, and metadata tags on the Activity span
    result.TraceOutcome("ExecutePayment", activity);
    
    // Increment metrics counter (BCL System.Diagnostics.Metrics) based on outcome
    if (result.IsSuccess)
    {
        ResultMetrics.StaticTrackSuccess("ExecutePayment");
    }
    else
    {
        ResultMetrics.StaticTrackFailure("ExecutePayment", result.Error.Code, result.Error.Type.ToString());
    }

    return result;
}
```

### JSON Serialization & NativeAOT

`EricksonLopez.Result.Serialization` provides trim-safe `System.Text.Json` custom converters for `Result`, `Result<T>`, and `Error`.

```csharp
using System.Text.Json;
using EricksonLopez.Result.Serialization;

var options = new JsonSerializerOptions();
options.AddAppJsonSerializerContextResultConverters(); // Generated by EricksonLopez.Result.Serialization.Generators

// NativeAOT JSON Source Generation setup:
[JsonSerializable(typeof(OrderDto))]
[JsonSerializable(typeof(Result<OrderDto>))]
[JsonSerializable(typeof(Error))]
internal partial class AppJsonSerializerContext : JsonSerializerContext { }
```

### FluentValidation Integration

`EricksonLopez.Result.FluentValidation` maps `FluentValidation.Results.ValidationResult` directly into structured `Result` failures:

```csharp
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.FluentValidation;
using FluentValidation;
using FluentValidation.Results;

public sealed record CreateUserCommand(string Email, int Age);

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Age).GreaterThanOrEqualTo(18);
    }
}

public static class ValidationWorkflowExample
{
    public static async Task<Result> ValidateCommandAsync(
        IValidator<CreateUserCommand> validator,
        CreateUserCommand command,
        CancellationToken ct)
    {
        ValidationResult validationResult = await validator.ValidateAsync(command, ct);
        return validationResult.ToValidationResult();
    }
}
```

### MediatR Pipeline Behavior

`EricksonLopez.Result.MediatR` provides a pipeline behavior that intercepts unhandled exceptions in MediatR command and query handlers, wrapping them as structured `Result` failures:

```csharp
using EricksonLopez.Result.MediatR;

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddResultExceptionBehavior();
```

### Roslyn Diagnostic Analyzers

The `EricksonLopez.Result.Analyzers` package is bundled with the core `EricksonLopez.Result` package and enforces correctness and performance invariants at compile time:

| Diagnostic ID | Severity | Category | Description | CodeFix |
|---|:---:|---|---|:---:|
| `RESULT001` | ⚠️ Warning | Performance | `Result<T>` struct size exceeds 32 bytes — recommends using a class | ❌ |
| `RESULT003` | 🛑 **Error** | Usage | `ErrorBuilder.With*()` return value is discarded (mutation lost) | ✅ Assign Return |
| `RESULT004` | ⚠️ Warning | Performance | Lambda captures outer variable in pipeline (closure allocation) | ✅ Rewrite to `TState` |
| `RESULT005` | ⚠️ Warning | Performance | `Error.WithMetadata()` chained 3+ times consecutively without batching | ❌ |
| `RESULT006` | ⚠️ Warning | Performance | `ErrorBuilder.WithInnerError()` chained 2+ times consecutively | ❌ |
| `RESULT007` | ⚠️ Warning | Reliability | `HashSet<Error>` or LINQ deduplication used without `ErrorEqualityComparer.Strict` | ✅ Pass Comparer |
| `RESULT008` | ⚠️ Warning | Usage | `AddResultEndpointFilter()` used without explicit `.Produces<T>()` metadata | ❌ |
| `RESULT009` | ⚠️ Warning | Security | `ResultHttpOptions.IncludeDescription = true` set without environment guard | ❌ |
| `RESULT010` | ⚠️ Warning | Security | `Exception.Message` / `ToString()` / `StackTrace` leaked in `ResultExceptionBehavior` | ❌ |
| `RESULT012` | ⚠️ Warning | Usage | Method returns `default(Result)` or `default(Result<T>)` | ✅ Replace Default |
| `RESULT013` | ⚠️ Warning | Usage | Avoid implicit bool conversion of Result in condition contexts | ✅ Check `.IsSuccess` |
| `RESULT014` | ⚠️ Warning | Reliability | Potentially uninitialized `Result` evaluated in boolean condition | ❌ |
| `RESULT_OTEL_001` | ℹ️ Info | Observability | `TraceOutcome()` called without `ResultMetrics` registered | ❌ |
| `RESULT_GEN_001` ¹ | ⚠️ Warning | Usage | `[JsonSerializable(typeof(Result))]` requires converter registration via `AddResultConverters()` | ❌ |
| `RESULT_DOM_001` ² | ⚠️ Warning | Usage | Invalid C# identifier, parameter type, or format placeholder in `.errors.json` / `.domainerrors.json` | ❌ |
| `RESULT_DOM_002` ² | ⚠️ Warning | Usage | Duplicate domain error factory method in `.errors.json` / `.domainerrors.json` | ❌ |
| `RESULT_DOM_003` ² | ⚠️ Warning | Usage | Malformed, deeply nested, or oversized JSON in `.errors.json` / `.domainerrors.json` | ❌ |
| `RESULT_DOM_004` ² | ⚠️ Warning | Usage | Unrecognized `type`, `severity`, or `retryability` value in `.errors.json` / `.domainerrors.json` | ❌ |

> ¹ **`RESULT_GEN_001`** is emitted by the Roslyn source generator in `EricksonLopez.Result.Serialization.Generators`, not by `EricksonLopez.Result.Analyzers`. To receive this diagnostic, install `EricksonLopez.Result.Serialization` (which bundles the generator). Users who only install the core package will not see this warning.
>
> ² **`RESULT_DOM_001`** through **`RESULT_DOM_004`** are emitted by `EricksonLopez.Result.DomainErrors.Generators`.

---

## 🧪 Testing & Quality

### Fluent Assertions API

`EricksonLopez.Result.Testing` simplifies unit test assertions with a declarative, chainable API:

```csharp
using EricksonLopez.Result.Testing;
using Xunit;

public class UserServiceTests
{
    [Fact]
    public void GetUser_ShouldReturnSuccess_WhenUserExists()
    {
        Result<User> result = _userService.GetUser(existingId);

        User user = result.ShouldBeSuccess();
        Assert.Equal("Erickson", user.Name);
    }

    [Fact]
    public async Task GetUserAsync_ShouldReturnFailure_WhenNotFound()
    {
        Result<User> result = await _userService.GetUserAsync(nonExistingId);

        result.ShouldBeFailure()
              .ShouldHaveErrorCode("User.NotFound")
              .ShouldHaveErrorType(ErrorType.NotFound);
    }
}
```

### Test Framework Adapters

When testing with specific frameworks, test failure assertions surface using native exception types:

```bash
# xUnit: Failures throw Xunit.Sdk.XunitException
dotnet add package EricksonLopez.Result.Testing.XUnit

# NUnit: Failures throw NUnit.Framework.AssertionException
dotnet add package EricksonLopez.Result.Testing.NUnit
```

### ValueTask & Async Deadlock Avoidance

The testing suite avoids standard `Task.Result` or `ValueTask.GetAwaiter().GetResult()` anti-patterns that induce deadlocks in synchronization contexts. All assertions fully support asynchronous evaluation:

```csharp
await resultTask.ShouldBeSuccessAsync();
await resultTask.ShouldBeFailureAsync();
```

### Mutation Testing & Quality Gates

The test suite enforces rigorous quality guarantees verified across CI/CD:

- **≥99.0% Line Coverage** and **≥95.0% Branch Coverage** across the production suite (verified on `.NET 10.0 LTS` across all 21 test and Native AOT suites).
- **Stryker.NET Mutation Testing** with **≥98% Global Mutation Score** (certified **100.00%** on non-excluded mutants on Core, `break: 95`). See [ADR-013](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/adr/adr-013-mutation-testing-equivalent-mutants.md) and [Mutation Score Breakdown](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/mutation-score.md).
- Zero surviving mutants across all monadic combinators, validation aggregators, and struct state machines.

---

## ⚡ Performance Benchmarks

### Result Construction Benchmark

> **Environment:** BenchmarkDotNet v0.15.8, Linux Ubuntu 24.04.5 LTS, AMD EPYC 7763 2.45GHz (1 CPU, 4 logical / 2 physical cores), `.NET 10.0.12` (`.NET SDK 10.0.401`), X64 RyuJIT x86-64-v3 (source: [`benchmarks/results/results/`](https://github.com/ericksonlopezf/dotnet-result/tree/main/benchmarks/results/results))

| Method | Mean | Median | Allocated |
|---|---:|---:|---:|
| `Success_NonGeneric` (`Result.Success()`) | 0.0000 ns | 0.0000 ns | **0 B** |
| `Failure_NonGeneric` (`Result.Failure(err)`) | 0.0000 ns | 0.0000 ns | **0 B** |
| `Success_Int` (`Result.Success(42)`) | 0.0000 ns | 0.0000 ns | **0 B** |
| `ImplicitConversion_Value` (`T → Result<T>`) | 0.0000 ns | 0.0000 ns | **0 B** |
| `Failure_Int` (`Result.Failure<int>(err)`) | 0.0001 ns | 0.0000 ns | **0 B** |
| `ImplicitConversion_Error` (`Error → Result<T>`) | 0.0002 ns | 0.0000 ns | **0 B** |
| `Success_String` (`Result.Success("value")`) | 0.2335 ns | 0.2334 ns | **0 B** |
| `Success_Guid` (`Result.Success(Guid.NewGuid())`) | 657.6310 ns | 657.4087 ns | **0 B** |

> ⚠️ `Success_Guid` latency comes from `Guid.NewGuid()` OS entropy generation, not from the `Result<T>` wrapper. The `Result<T>` envelope always allocates **0 B** on success paths (and **0 B** on cached sentinel failures).

### Pipeline Operations Benchmark

> **Environment:** BenchmarkDotNet v0.15.8, Linux Ubuntu 24.04.5 LTS, AMD EPYC 7763 2.45GHz, `.NET 10.0.12`, X64 RyuJIT x86-64-v3 (source: [`EricksonLopez.Result.Benchmarks.ResultPipelineBenchmarks-report-github.md`](https://github.com/ericksonlopezf/dotnet-result/blob/main/benchmarks/results/results/EricksonLopez.Result.Benchmarks.ResultPipelineBenchmarks-report-github.md))

| Method | Mean | Allocated | Alloc Ratio |
|---|---:|---:|---:|
| `Map_Success_Lambda` | 0.5443 ns | **0 B** | 0.00 |
| `Tap_Success_Lambda` | 0.8428 ns | **0 B** | 0.00 |
| `Map_Failure_Lambda` | 0.8556 ns | **0 B** | 0.00 |
| `Map_Failure_TState` | 1.0299 ns | **0 B** | 0.00 |
| `Ensure_Success_Fails` | 1.1874 ns | **0 B** | 0.00 |
| `Map_Success_TState` | 1.2053 ns | **0 B** | 0.00 |
| `Ensure_Success_Passes_TState` | 1.2353 ns | **0 B** | 0.00 |
| `Tap_Success_TState` | 1.8646 ns | **0 B** | 0.00 |
| `Bind_Failure_Lambda` | 3.7344 ns | **0 B** | 0.00 |
| `Bind_Success_Lambda` | 4.6837 ns | **0 B** | 0.00 |
| `Bind_Success_TState` | 4.7037 ns | **0 B** | 0.00 |
| `FullPipeline_TState` | 17.3640 ns | **32 B** | 0.50 |
| `Match_Success_Lambda` | 30.6002 ns | **32 B** | 0.50 |
| `Match_Success_TState` | 34.2845 ns | **40 B** | 0.62 |

---

## 🌐 Compatibility & Technical Matrix

### Framework & NativeAOT Support

| Package | Target Framework | NativeAOT | Trimmable | Notes |
|---|:---:|:---:|:---:|---|
| `EricksonLopez.Result` | `net10.0` | ✅ Certified | ✅ Certified | Zero reflection in core types; bundles Roslyn analyzers |
| `EricksonLopez.Result.Generic` | `net10.0` | ✅ Certified | ✅ Certified | Struct layout with zero reflection |
| `EricksonLopez.Result.Maybe` | `net10.0` | ✅ Certified | ✅ Certified | Struct layout with zero reflection |
| `EricksonLopez.Result.AspNetCore` | `net10.0` | ✅ Certified | ✅ Certified | STJ source generator compatible |
| `EricksonLopez.Result.OpenApi` | `net10.0` | ✅ Certified | ✅ Certified | Minimal API OpenAPI metadata |
| `EricksonLopez.Result.OpenTelemetry` | `net10.0` | ✅ Certified | ✅ Certified | Native BCL Activity & Metrics |
| `EricksonLopez.Result.Serialization` | `net10.0` | ✅ Certified | ✅ Certified | Source-generated `JsonSerializerContext`; bundles generator |
| `EricksonLopez.Result.Serialization.Generators` | `netstandard2.0` | ✅ Tool | ✅ Tool | Roslyn Source Generator (compile time) |
| `EricksonLopez.Result.DomainErrors.Generators` | `netstandard2.0` | ✅ Tool | ✅ Tool | Roslyn Source Generator (compile time) |
| `EricksonLopez.Result.FluentValidation` | `net10.0` | ✅ Certified | ✅ Certified | No reflection in mapping layer |
| `EricksonLopez.Result.MediatR` | `net10.0` | ❌ Incompatible | ❌ Incompatible | MediatR uses dynamic reflection (`IsAotCompatible=false`, `EX-AOT-PARTIAL`; [ADR-018](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/adr/adr-018-result-mediatr-non-aot-governance-and-deprecation-roadmap.md)) |
| `EricksonLopez.Result.EntityFrameworkCore` | `net10.0` | ❌ Incompatible | ❌ Incompatible | `Microsoft.EntityFrameworkCore` dynamic `IQueryable` LINQ pipelines rely on unannotated runtime expressions (`IsAotCompatible=false`, `EX-AOT-PARTIAL`) |
| `EricksonLopez.Result.Polly` | `net10.0` | ✅ Certified | ✅ Certified | Resilience pipeline & retry integration |
| `EricksonLopez.Result.MassTransit` | `net10.0` | ❌ Incompatible | ❌ Incompatible | MassTransit pipeline filters rely on dynamic reflection/dispatch (`IsAotCompatible=false`, `EX-AOT-PARTIAL`; [ADR-025](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/adr/adr-025-masstransit-result-consumer-pipeline.md)) |
| `EricksonLopez.Result.Dapr` | `net10.0` | ✅ Certified | ✅ Certified | Dapr state store & Pub/Sub bindings (`IsAotCompatible=true`, `EnableTrimAnalyzer=true`) |
| `EricksonLopez.Result.Grpc` | `net10.0` | ✅ Certified | ✅ Certified | gRPC server interceptor & status code mapping |
| `EricksonLopez.Result.Testing` | `net10.0` | ✅ Certified | ✅ Certified | Framework-agnostic test assertions library |
| `EricksonLopez.Result.Testing.XUnit` | `net10.0` | ❌ Incompatible | ❌ Incompatible | xUnit test runner adapter relies on runtime reflection (`IsAotCompatible=false`, `EX-AOT-PARTIAL`) |
| `EricksonLopez.Result.Testing.NUnit` | `net10.0` | ❌ Incompatible | ❌ Incompatible | NUnit test runner adapter relies on runtime reflection (`IsAotCompatible=false`, `EX-AOT-PARTIAL`) |
| `EricksonLopez.Result.Analyzers` | `netstandard2.0` | ✅ Tool | ✅ Tool | Roslyn Analyzer (runs inside compiler) |

### HTTP Status Code Mapping Matrix

| `ErrorType` | HTTP Status Code | RFC 9457 Title | Typical Domain Scenario |
|---|:---:|---|---|
| `Validation` | **400 Bad Request** | Bad Request | Input validation failure, invariant violation |
| `Unauthorized` | **401 Unauthorized** | Unauthorized | Missing or expired authentication token |
| `Forbidden` | **403 Forbidden** | Forbidden | Insufficient permissions for requested resource |
| `NotFound` | **404 Not Found** | Not Found | Entity or aggregate root does not exist |
| `Conflict` | **409 Conflict** | Conflict | Concurrency conflict, duplicate unique key |
| `Domain` | **422 Unprocessable Entity** | Domain Rule Violation | Business rule violation or domain entity invariant failure |
| `Unavailable` | **503 Service Unavailable** | Service Unavailable | Downstream dependency or circuit breaker tripped |
| `Infrastructure` | **500 Internal Server Error** | Infrastructure Error | Database, file system, or network I/O connectivity failure |
| `Failure` | **500 Internal Server Error** | Operation Failed / Internal Server Error | General unclassified domain or operation failure |
| `Unexpected` | **500 Internal Server Error** | Internal Server Error | Unhandled critical system exception or runtime fault |
| `Custom` | **500 Internal Server Error** | Application Error | Application-defined error type (status code configurable) |

---

> **Target Framework & Lifecycle Policy**: Pure `.NET 10` (`net10.0` Modern LTS) runtime floor with zero legacy polyfills and Native AOT & trimming compatibility across core and 12 runtime packages (with explicit `EX-AOT-PARTIAL` exemptions on `EntityFrameworkCore`, `MassTransit`, `MediatR`, `Testing.XUnit`, and `Testing.NUnit`) — alongside `.NET Standard 2.0` (`netstandard2.0`) exclusively for Roslyn analyzers and incremental source generators.

## 🏛️ Architecture & Design Principles

### Railway-Oriented Programming (ROP) Flow

```mermaid
flowchart TD
    Start["Input Data"] --> Ensure{"Ensure(predicate)"}
    Ensure -- "Pass" --> Bind["Bind(Async Service Call)"]
    Ensure -- "Fail" --> FailTrack["Return Result.Failure"]
    
    Bind -- "Success" --> Map["Map(To DTO)"]
    Bind -- "Failure" --> FailTrack
    
    Map --> Tap["Tap(Side Effects / Logging)"]
    Tap --> Match{"Match / ToHttpResult"}
    
    Match -- "Ok" --> OkRes["200 OK / 204 NoContent"]
    Match -- "Error" --> ProbRes["ProblemDetails RFC 9457"]
```

### Struct Memory Layout & State Lifecycle

`Result` and `Result<TValue>` use a 3-state discriminant (`Uninitialized = 0`, `Success = 1`, `Failure = 2`) guaranteeing zero default initialization bugs:

```mermaid
stateDiagram-v2
    [*] --> Uninitialized : "default(Result) / default(Result<T>)"
    Uninitialized --> Success : "Result.Success() / Result.Success(value)"
    Uninitialized --> Failure : "Result.Failure(error)"
    
    state Success {
        S1 : "IsSuccess = true, IsFailure = false"
        S2 : "Value = Valid Instance"
        S3 : "Error = Throws InvalidOperationException"
    }
    
    state Failure {
        F1 : "IsSuccess = false, IsFailure = true"
        F2 : "Value = Throws InvalidOperationException"
        F3 : "Error = Valid Error Instance"
    }

    state Uninitialized {
        U1 : "IsUninitialized = true"
        U2 : "Value = Throws InvalidOperationException"
        U3 : "Error = WellKnownErrors.UninitializedError"
    }
```

### Architectural Boundaries & Non-Goals

- **Result Envelope Ownership**: `EricksonLopez.Result` models expected success/failure outcomes, error taxonomy, and synchronous/asynchronous monadic combinators. It does **not** enforce field-level scalar validation rules (`EricksonLopez.DomainPrimitives` / `FluentValidation`), dispatch CQRS commands (`EricksonLopez.Mediator`), or manage retry state machines (`EricksonLopez.Resilience` / `Polly`).
- **No Exceptions for Business Control Flow**: Expected domain, validation, and infrastructure outcomes are represented explicitly via `Result`, `Result<TValue>`, `Result<TValue, TError>`, and `Maybe<T>`; exceptions remain reserved for truly unrecoverable faults and invariant contract violations (such as eager `ArgumentNullException` on `null` combinator delegates in `v4.0.0`).

---

## 🛡️ Best Practices & Anti-Patterns

### Recommended vs Avoid

| Scenario | ❌ Avoid | ✅ Recommended |
|---|---|---|
| **Domain Failures** | Throwing `NotFoundException` or `ValidationException` | Returning `Result<T>` with semantic `Error.NotFound()` |
| **High-Throughput Pipelines** | Lambda capturing outer variables (`.Ensure(x => x > limit)`) | Passing `TState` via static lambda (`.Ensure(limit, static (l, x) => x > l)`) |
| **Unwrapping Values** | Accessing `.Value` directly without checking `IsSuccess` | Using `.Match()`, `.TryGetValue()`, or tuple destructuring |
| **Uninitialized Structs** | Returning `default(Result)` or `default(Result<T>)` | Returning `Result.Success(...)` or `Result.Failure(...)` (Enforced by `RESULT012`) |
| **Error Collections** | `new HashSet<Error>()` with default equality | `new HashSet<Error>(ErrorEqualityComparer.Strict)` (Enforced by `RESULT007`) |
| **Minimal APIs** | Using `AddResultEndpointFilter()` without `.Produces<T>()` | Calling `.ToHttpResult()` or pairing with `.ProducesResult<T>()` (Enforced by `RESULT008`) |
| **Compound Errors** | Chaining `.WithMetadata()` 3+ times consecutively | Using `ErrorBuilder` or passing a dictionary (Enforced by `RESULT005`) |

---

## ⚠️ Troubleshooting & Common Pitfalls

> [!CAUTION]
> Review the following common pitfalls that can produce unexpected runtime behavior:

### 1. `default(Result)` evaluates silently as `false` in boolean context
`Result` and `Result<T>` are structs. An uninitialized struct (`default`) has `ResultState.Uninitialized`. Both `IsSuccess` and `IsFailure` evaluate to `false`. Always check `res.IsUninitialized` or avoid returning default structs (enforced by Roslyn analyzer `RESULT012`).

### 2. `AddResultEndpointFilter()` requires `.Produces<T>()` or `.ProducesResult<T>()`
`AddResultEndpointFilter()` unwraps results dynamically via `IResultOutcome`. To ensure Swagger/OpenAPI generators infer the proper response DTO schema instead of `object`, always chain `.ProducesResult<T>()` (enforced by `RESULT008`).

### 3. `HashSet<Error>` deduplicates errors with identical semantic fields
By default, `Error.Equals()` compares only the 5 domain fields (`Code`, `Description`, `Type`, `Severity`, `Retryability`). If collections must distinguish errors by `TraceId`, `CorrelationId`, or `Metadata`, explicitly provide `ErrorEqualityComparer.Strict` (enforced by `RESULT007`).

### 4. `ErrorBuilder` mutation discarded when return value is not assigned
`ErrorBuilder` is a stack-allocated `readonly struct`. Calling `.WithInnerError()` or `.WithMetadata()` returns a mutated copy. Discarding the return value loses the added data (enforced as a compile error by `RESULT003`).

---

## 🌐 Part of the EricksonLopez Ecosystem

`EricksonLopez.Result` is a foundational component of the [**EricksonLopez**](https://ericksonlopez.dev) open-source library ecosystem:

- ⚡ **EricksonLopez.Result** — High-Performance Struct-Based Result Pattern & Telemetry.
- 🧩 [**EricksonLopez.DomainPrimitives**](https://github.com/ericksonlopezf/dotnet-domain-primitives) — Strongly-Typed IDs, Guards, and Validation Primitives.
- 📣 [**EricksonLopez.Events**](https://github.com/ericksonlopezf/dotnet-events) — Domain & Integration Event Contracts.
- 🧱 [**EricksonLopez.SharedKernel**](https://github.com/ericksonlopezf/dotnet-shared-kernel) — Entities, Aggregate Roots, and DDD Building Blocks.
- 🔍 [**EricksonLopez.Specification**](https://github.com/ericksonlopezf/dotnet-specification) — Composable AOT-First Specification Pattern.

---

## 🤝 Contributing

We welcome contributions, bug reports, documentation improvements, and feature suggestions!

### Development Setup

1. **Prerequisites:** [.NET 10.0 LTS SDK](https://dotnet.microsoft.com/download), Git, and an IDE (Rider, Visual Studio 2022+, or VS Code).
2. **Build Solution:**
   ```bash
   dotnet build EricksonLopez.Result.slnx --configuration Release
   ```
3. **Run All Tests:**
   ```bash
   dotnet test EricksonLopez.Result.slnx --configuration Release
   ```
4. **Run Mutation Tests:**
   ```bash
   # Core Result library
   cd tests/EricksonLopez.Result.Tests && dotnet stryker

   # Specific subsystems (from repository root using subsystem config):
   dotnet stryker --config-file stryker-aspnetcore-config.json
   dotnet stryker --config-file stryker-mediatr-config.json
   dotnet stryker --config-file stryker-fluentvalidation-config.json
   ```
   > See repository root for all 20 `stryker*-config.json` configuration profiles and [`docs/mutation-score.md`](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/mutation-score.md).

Please read our [Contributing Guide](https://github.com/ericksonlopezf/dotnet-result/blob/main/CONTRIBUTING.md), [Code of Conduct](https://github.com/ericksonlopezf/dotnet-result/blob/main/CODE_OF_CONDUCT.md), and [Security Policy](https://github.com/ericksonlopezf/dotnet-result/blob/main/SECURITY.md) before submitting pull requests.

---

## 📄 License

Distributed under the [MIT License](https://github.com/ericksonlopezf/dotnet-result/blob/main/LICENSE). Copyright © 2026 Erickson Lopez.
