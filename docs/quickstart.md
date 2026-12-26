# Quickstart — EricksonLopez.Result

Get started with **EricksonLopez.Result** in under 3 minutes. Eliminate exceptions for business control flow using high-performance railway-oriented programming primitives.

---

## 1. Installation

Install the package via the .NET CLI:

```bash
dotnet add package EricksonLopez.Result
```

---

## 2. Returning `Result<T>` vs Domain Errors

Return explicit success values or typed errors from domain methods:

```csharp
using System;
using EricksonLopez.Result;

namespace InventoryApp.Catalog;

public sealed record Product(Guid Id, string Sku, decimal Price);

public static class ProductValidator
{
    public static Result<Product> CreateProduct(string sku, decimal price)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            return Error.Validation("Product.InvalidSku", "SKU cannot be empty.");
        }

        if (price <= 0m)
        {
            return Error.Validation("Product.InvalidPrice", "Price must be greater than zero.");
        }

        return new Product(Guid.NewGuid(), sku.ToUpperInvariant(), price);
    }
}
```

---

## 3. Safe Monadic Consumption via `.Match()`

Consume results deterministically without exceptions:

```csharp
using System;
using EricksonLopez.Result;
using InventoryApp.Catalog;

var result = ProductValidator.CreateProduct("WIDGET-01", 19.99m);

string response = result.Match(
    onSuccess: product => $"Created product {product.Sku} with ID {product.Id}",
    onFailure: error => $"Error [{error.Code}]: {error.Description}"
);

Console.WriteLine(response);
```

---

## 4. Declarative Chaining via Monadic Combinators

Chain operations cleanly with `.Ensure()`, `.Tap()`, and `.Map()`:

```csharp
using System;
using EricksonLopez.Result;
using InventoryApp.Catalog;

public static class PricingService
{
    public static Result<decimal> CalculateDiscountedPrice(string sku, decimal price, decimal discountPercentage)
    {
        return ProductValidator.CreateProduct(sku, price)
            .Ensure(p => discountPercentage is >= 0m and <= 100m, Error.Validation("Discount.Invalid", "Discount must be 0-100%."))
            .Map(p => p.Price * (1m - (discountPercentage / 100m)));
    }
}
```

---

## 5. When to Use & Next Steps

- **When to Use**: Expected validation, domain invariant, authorization, and integration failures where callers should explicitly handle failure outcomes.
- **When NOT to Use**: Truly fatal runtime exceptions (`OutOfMemoryException`, `StackOverflowException`), cooperative `OperationCanceledException`, or optional lookups where absence is not an error (use `Maybe<T>` from `EricksonLopez.Result.Maybe`).
- **Next Steps**: Read [Getting Started](getting-started.md), explore the [Cookbook](cookbook.md), or run the interactive showcase (`dotnet run --project samples/EricksonLopez.Result.Showcase/EricksonLopez.Result.Showcase.csproj -- --all`).
