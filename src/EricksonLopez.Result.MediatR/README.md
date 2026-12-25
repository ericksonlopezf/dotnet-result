# EricksonLopez.Result.MediatR

Legacy transitional MediatR pipeline exception-handling bridge (`ResultExceptionBehavior<TRequest, TResponse>`) for `EricksonLopez.Result`, wrapping unhandled non-fatal handler exceptions into sanitized `Result` / `Result<T>` failures. Marked `IsAotCompatible=false` and `IsTrimmable=false`; migrate to MIT-licensed [`EricksonLopez.Mediator`](https://github.com/ericksonlopezf/dotnet-mediator) for Native AOT support.

> **Full Ecosystem Documentation:** [Repository README](https://github.com/ericksonlopezf/dotnet-result#readme) | [Official Docs](https://github.com/ericksonlopezf/dotnet-result/tree/main/docs) | [Web Portal](https://ericksonlopez.dev/result)

> [!WARNING]
> **Legacy Transitional Bridge, Non-AOT Package & Third-Party License Notice:**
> `EricksonLopez.Result.MediatR` is MIT-licensed, but its transitive dependency `MediatR` (`14.x`) is distributed by Lucky Penny Software under the Reciprocal Public License 1.5 (RPL-1.5) / commercial license. Because `MediatR` and `ResultExceptionBehavior` rely on runtime generic instantiation (`MakeGenericMethod`) and `Expression.Lambda.Compile()`, this package is **not** compatible with Native AOT or trimming (`<IsAotCompatible>false</IsAotCompatible>`). See [ADR-018](https://github.com/ericksonlopezf/dotnet-result/blob/main/docs/adr/adr-018-result-mediatr-non-aot-governance-and-deprecation-roadmap.md).

## Installation

```bash
dotnet add package EricksonLopez.Result.MediatR
```

## Quick Start

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Result;
using EricksonLopez.Result.MediatR;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateOrderCommand).Assembly));

// Wraps unhandled non-fatal exceptions into sanitized Error.Unexpected("Handler.UnexpectedException", ...)
services.AddResultExceptionBehavior();

public sealed record CreateOrderCommand(string Sku) : IRequest<Result<Guid>>;

public sealed class CreateOrderHandler : IRequestHandler<CreateOrderCommand, Result<Guid>>
{
    public Task<Result<Guid>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
        => Task.FromResult(Result.Success(Guid.NewGuid()));
}
```

## Key Types & Capabilities

| Type / Extension | Responsibility | Native AOT |
|---|---|:---:|
| `ResultExceptionBehavior<TRequest, TResponse>` | `IPipelineBehavior<TRequest, TResponse>` catching non-fatal handler exceptions into `Result` / `Result<T>` with sanitized `"Handler.UnexpectedException"` default | ❌ |
| `ResultMediatRExtensions.AddResultExceptionBehavior(...)` | Registers `ResultExceptionBehavior<,>` as transient `IPipelineBehavior<,>` and optional custom `Func<Exception, Error>` singleton | ❌ |
