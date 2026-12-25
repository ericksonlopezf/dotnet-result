# Level 10 — Enterprise Architecture: Clean Architecture, DDD & CQRS

> **Ecosystem:** `EricksonLopez.Result` | **Audience:** Enterprise Architects, Principal Engineers | **Complexity:** Level 10 (Mastery) | **Scope:** Production Systems | **Language:** English

---

## 1. Supported Architectural Topologies

`EricksonLopez.Result` was engineered to integrate naturally into Clean Architecture, Hexagonal, and Domain-Driven Design (DDD) enterprise systems:

```mermaid
flowchart TD
    subgraph Presentation ["1. API and Presentation Layer"]
        Endpoint["Minimal API Endpoint"]
        Filter["ResultEndpointFilter"]
        Problem["RFC 9457 ProblemDetails"]
    end

    subgraph Application ["2. Application and Use Case Layer"]
        CommandHandler["Command Handler"]
        QueryHandler["Query Handler"]
        Pipeline["Validation & Result Pipeline"]
    end

    subgraph Domain ["3. Domain Layer"]
        Entity["Aggregate Root / Entity"]
        ValueObject["Value Object"]
        DomainRule["Domain Invariants"]
        GenericResult["Result<TValue, TError>"]
    end

    subgraph Infrastructure ["4. Infrastructure Layer"]
        Repo["Repository / Unit of Work"]
        DB["Database / Cache"]
        Gateway["External Payment Gateway"]
    end

    Endpoint --> Filter
    Filter --> CommandHandler
    Filter --> QueryHandler
    CommandHandler --> Pipeline
    Pipeline --> Entity
    Entity --> DomainRule
    CommandHandler --> Repo
    Repo --> DB
    CommandHandler --> Gateway
    Filter --> Problem
```

---

## 2. Domain Layer: Aggregate Roots & Invariants

At the core of the domain model, entity factories and business mutation methods never throw exceptions for anticipated rule violations; they return `Result` or `Result<T>`:

```csharp
public sealed class BankAccount
{
    public Guid Id { get; }
    public decimal Balance { get; private set; }

    public Result Deposit(decimal amount)
    {
        if (amount <= 0)
            return Result.Failure(Error.Validation("Account.InvalidAmount", "Deposit amount must be positive."));

        Balance += amount;
        return Result.Success();
    }

    public Result Withdraw(decimal amount)
    {
        if (amount <= 0)
            return Result.Failure(Error.Validation("Account.InvalidAmount", "Withdrawal amount must be positive."));

        if (Balance < amount)
            return Result.Failure(Error.Conflict("Account.InsufficientFunds", "Insufficient funds for withdrawal."));

        Balance -= amount;
        return Result.Success();
    }
}
```

---

## 3. Application Layer: Use Cases & CQRS

Application services and CQRS handlers orchestrate workflows across domain aggregates, repositories, and external gateways using Railway-Oriented Programming:

```csharp
using EricksonLopez.Result;

public sealed record WithdrawFundsCommand(Guid AccountId, decimal Amount);
public sealed record TransactionReceipt(Guid AccountId, decimal Amount, DateTime TimestampUtc);

public sealed class WithdrawFundsHandler
{
    private readonly IAccountRepository _repository;
    private readonly IUnitOfWork _uow;

    public WithdrawFundsHandler(IAccountRepository repository, IUnitOfWork uow)
    {
        _repository = repository;
        _uow = uow;
    }

    public async Task<Result<TransactionReceipt>> HandleAsync(WithdrawFundsCommand cmd, CancellationToken ct)
    {
        return await _repository.GetByIdAsync(cmd.AccountId, ct)
            .ToResult(Error.NotFound("Account.NotFound", $"Account '{cmd.AccountId}' does not exist."))
            .Bind(acc => acc.Withdraw(cmd.Amount).Map(() => acc))
            .Bind(async acc =>
            {
                await _uow.SaveChangesAsync(ct);
                return Result.Success(new TransactionReceipt(acc.Id, cmd.Amount, DateTime.UtcNow));
            });
    }
}
```

---

## 4. Presentation Layer: Minimal APIs & HTTP Boundaries

The presentation layer remains purely declarative. Handlers delegate to application commands and project results into RFC 9457 ProblemDetails:

```csharp
app.MapPost("/accounts/{id}/withdraw", async (Guid id, WithdrawDto dto, WithdrawFundsHandler handler, CancellationToken ct) =>
{
    return await handler.HandleAsync(new WithdrawFundsCommand(id, dto.Amount), ct);
})
.AddResultEndpointFilter()
.ProducesResult<TransactionReceipt>(StatusCodes.Status200OK)
.ProducesResultProblemDetails();
```

---

## 5. Summary of Layer Boundaries

| Layer | Input Boundary | Output Boundary | Error Translation Responsibility |
|---|---|---|---|
| **Infrastructure** | Network / SQL exceptions | `Result.Try` / `Maybe<T>` | Translates driver exceptions into `Error.Unavailable` or `Error.Infrastructure` |
| **Domain** | Business commands | `Result` / `Result<T>` | Enforces business invariants returning `Error.Validation` or `Error.Conflict` |
| **Application** | CQRS Commands / Queries | `Result<TResponse>` | Orchestrates domain transactions and functional pipelines |
| **Presentation** | HTTP Requests | `IResult` (HTTP Status + RFC 9457) | `ToHttpResult()` maps `ErrorType` to standard HTTP status codes |

---

## Conclusion
You have explored all **11 levels of the `EricksonLopez.Result` Progressive Showcase**. Refer to the **[Cookbook](../cookbook.md)** and the **[Package Reference](../package-reference.md)** for specialized production recipes and deep architectural specifications.
