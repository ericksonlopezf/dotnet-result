# Getting Started with EricksonLopez.Result

> **Ecosystem:** `EricksonLopez.Result` | **Target Frameworks:** `.NET 10.0 LTS` (`net10.0`), `.NET Standard 2.0` (`netstandard2.0` for Roslyn Analyzers & Generators) | **Runtime:** Native AOT & Trimming Compatible on Core + 12 runtime packages (`EX-AOT-PARTIAL` on `EntityFrameworkCore`, `MassTransit`, `MediatR`, `Testing.XUnit`, `Testing.NUnit`)

---

## 1. Overview

`EricksonLopez.Result` is a zero-allocation, railway-oriented functional error-handling library for .NET. It replaces control-flow exceptions with explicit, strongly-typed `Result` and `Result<TValue>` value types, rich immutable `Error` descriptors, and first-class integrations across ASP.NET Core, Entity Framework Core, Polly v8, FluentValidation, OpenTelemetry, MassTransit, Dapr, and gRPC.

---

## 2. Installation

Install the core package and any required satellite integrations via the .NET CLI:

```bash
# Core Result, Result<TValue>, and Error primitives (bundles EricksonLopez.Result.Analyzers)
dotnet add package EricksonLopez.Result

# Optional option type (Maybe<T>) and strongly-typed Result<TValue, TError>
dotnet add package EricksonLopez.Result.Maybe
dotnet add package EricksonLopez.Result.Generic

# Compile-time Roslyn analyzers and source generators (optional standalone)
dotnet add package EricksonLopez.Result.Analyzers
dotnet add package EricksonLopez.Result.DomainErrors.Generators
dotnet add package EricksonLopez.Result.Serialization.Generators

# ASP.NET Core Minimal APIs, RFC 9457 ProblemDetails, and OpenAPI
dotnet add package EricksonLopez.Result.AspNetCore
dotnet add package EricksonLopez.Result.OpenApi

# Observability, Resilience, Validation, and Persistence adapters
dotnet add package EricksonLopez.Result.OpenTelemetry
dotnet add package EricksonLopez.Result.Polly
dotnet add package EricksonLopez.Result.FluentValidation
dotnet add package EricksonLopez.Result.EntityFrameworkCore
```

---

## 3. Core Concepts & First Usage

All compilation units in the `EricksonLopez.*` ecosystem enforce `<ImplicitUsings>disable</ImplicitUsings>` and explicit imports.

### 3.1 Returning `Result` and `Result<TValue>`

```csharp
using System;
using EricksonLopez.Result;

public sealed record Invoice(Guid Id, decimal Amount);

public static class BillingService
{
    public static Result<Invoice> IssueInvoice(decimal amount)
    {
        if (amount <= 0m)
        {
            return Error.Validation(
                code: "Invoice.InvalidAmount",
                description: "Invoice amount must be strictly greater than zero.");
        }

        return new Invoice(Guid.CreateVersion7(), amount);
    }
}
```

### 3.2 Consuming Outcomes Safely

Never access `.Value` blindly without checking `.IsSuccess`. Prefer exhaustive pattern matching (`Match`), `TryGetValue`, or C# tuple deconstruction:

```csharp
using System;
using EricksonLopez.Result;

Result<Invoice> result = BillingService.IssueInvoice(250.00m);

// 1. Exhaustive pattern matching
string message = result.Match(
    onSuccess: invoice => $"Issued invoice {invoice.Id} for {invoice.Amount:C}",
    onFailure: error => $"Failed [{error.Code}]: {error.Description}");

Console.WriteLine(message);

// 2. TryGetValue idiom
if (result.TryGetValue(out Invoice? issued))
{
    Console.WriteLine($"Invoice ID: {issued.Id}");
}
```

### 3.3 Railway-Oriented Composition (`Bind`, `Map`, `Ensure`, `Tap`)

Chain domain operations declaratively without nested `if` statements:

```csharp
using System;
using EricksonLopez.Result;

Result<string> receipt = BillingService.IssueInvoice(500.00m)
    .Ensure(inv => inv.Amount <= 10_000m, Error.Domain("Invoice.LimitExceeded", "Requires manual approval."))
    .Tap(inv => Console.WriteLine($"Auditing invoice {inv.Id}"))
    .Map(inv => $"RECEIPT-{inv.Id:N}");
```

---

## 4. ASP.NET Core & RFC 9457 ProblemDetails Integration

Register `AddResultProblemDetails` in `Program.cs` and attach `AddResultEndpointFilter` to your Minimal API endpoints or route groups:

```csharp
using EricksonLopez.Result;
using EricksonLopez.Result.AspNetCore;
using EricksonLopez.Result.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddResultProblemDetails(options =>
{
    options.DefaultSuccessStatusCode = StatusCodes.Status200OK;
    options.IncludeTraceId = true;
    options.ConfigureStatusCode(ErrorType.Validation, StatusCodes.Status422UnprocessableEntity);
});

var app = builder.Build();

var api = app.MapGroup("/api/invoices")
    .AddResultEndpointFilter();

api.MapPost("/", (decimal amount) => BillingService.IssueInvoice(amount))
   .ProducesResult<Invoice>(StatusCodes.Status200OK)
   .ProducesResultProblemDetails();

await app.RunAsync();
```

---

## 5. Next Steps

- **[Level 01 — Quick Start](showcase/level-01-quickstart.md)** — Progressive Showcase walkthrough.
- **[Error Builder Guide](error-builder.md)** — Fluent error construction, metadata, and error taxonomies.
- **[Cookbook](cookbook.md)** — Production-ready recipes for cumulative validation, async pipelines, and resilience.
- **[Architecture & ADR Index](architecture.md)** — Design invariants, memory layout, and Native AOT boundaries.

### Running the Executable Showcase Locally

```bash
# Requires .NET 10.0 LTS SDK (pinned in global.json as 10.0.100)
dotnet run --project samples/EricksonLopez.Result.Showcase/EricksonLopez.Result.Showcase.csproj -- --all
```

> **DI Lifetimes**: `AddResultHttpOptions`, `AddResultProblemDetails`, `AddResultExceptionHandler`, and `AddResultMetrics` register singleton options/metrics during startup (`ResultHttpOptions` freezes on the first request), whereas `AddResultExceptionBehavior` registers `ResultExceptionBehavior<TRequest, TResponse>` as `Transient` (`IPipelineBehavior<,>`).
