# Contributing to EricksonLopez.Result

Thank you for your interest in contributing to `EricksonLopez.Result`! We welcome contributions, bug reports, documentation enhancements, and feature suggestions.

---

## 📜 Code of Conduct

All contributors are expected to adhere to our [Code of Conduct](CODE_OF_CONDUCT.md). Please read it before participating.

---

## 🛠️ Development Setup

### Prerequisites

- **.NET 10.0 LTS SDK** (pinned via `global.json` as `10.0.100`, `rollForward: latestFeature`).
- Git
- An IDE such as JetBrains Rider, Visual Studio 2022+, or VS Code with C# Dev Kit.

### Repository Structure

```
dotnet-result/
├── src/
│   ├── EricksonLopez.Result/                         # Core struct-based Result & Error (+ bundled Analyzers)
│   ├── EricksonLopez.Result.Generic/                 # Strongly-typed Result<TValue, TError>
│   ├── EricksonLopez.Result.Maybe/                   # Struct-based Maybe<T> option type
│   ├── EricksonLopez.Result.AspNetCore/              # HTTP ProblemDetails & Minimal API filter
│   ├── EricksonLopez.Result.OpenApi/                 # Minimal API OpenAPI metadata extensions
│   ├── EricksonLopez.Result.DomainErrors.Generators/ # Incremental source generator for domain errors
│   ├── EricksonLopez.Result.FluentValidation/        # FluentValidation → Result conversion
│   ├── EricksonLopez.Result.MediatR/                 # MediatR pipeline exception behavior
│   ├── EricksonLopez.Result.EntityFrameworkCore/     # EF Core resilient operations & query extensions
│   ├── EricksonLopez.Result.Polly/                   # Polly v8 resilience pipelines with Result retry
│   ├── EricksonLopez.Result.MassTransit/             # MassTransit ResultFault contract & consume filter
│   ├── EricksonLopez.Result.Dapr/                    # Dapr state store & pub/sub bindings
│   ├── EricksonLopez.Result.Grpc/                    # gRPC server interceptor & status code mapping
│   ├── EricksonLopez.Result.OpenTelemetry/           # Activity tracing & BCL Metrics
│   ├── EricksonLopez.Result.Serialization/           # System.Text.Json converters
│   ├── EricksonLopez.Result.Serialization.Generators/# Source generator for AOT-safe converters
│   ├── EricksonLopez.Result.Analyzers/               # Roslyn diagnostic analyzers & code fixes
│   ├── EricksonLopez.Result.Testing/                 # Fluent test assertions (framework-agnostic)
│   ├── EricksonLopez.Result.Testing.XUnit/           # xUnit-specific assertion helpers
│   └── EricksonLopez.Result.Testing.NUnit/           # NUnit-specific assertion helpers
├── tests/
│   ├── EricksonLopez.Result.Tests/                   # Core solution unit tests
│   ├── EricksonLopez.Result.Generic.Tests/           # Generic Result unit tests
│   ├── EricksonLopez.Result.Maybe.Tests/             # Maybe<T> unit tests
│   ├── EricksonLopez.Result.AspNetCore.Tests/        # ASP.NET Core integration tests
│   ├── EricksonLopez.Result.OpenApi.Tests/           # OpenAPI integration tests
│   ├── EricksonLopez.Result.DomainErrors.Generators.Tests/ # Domain error generator unit tests
│   ├── EricksonLopez.Result.FluentValidation.Tests/  # FluentValidation tests
│   ├── EricksonLopez.Result.MediatR.Tests/           # MediatR behavior tests
│   ├── EricksonLopez.Result.EntityFrameworkCore.Tests/ # EF Core adapter tests
│   ├── EricksonLopez.Result.Polly.Tests/             # Polly resilience tests
│   ├── EricksonLopez.Result.MassTransit.Tests/       # MassTransit consumer tests
│   ├── EricksonLopez.Result.Dapr.Tests/              # Dapr integration tests
│   ├── EricksonLopez.Result.Grpc.Tests/              # gRPC interceptor tests
│   ├── EricksonLopez.Result.OpenTelemetry.Tests/     # Activity & Metrics tests
│   ├── EricksonLopez.Result.Serialization.Tests/     # JSON converter tests
│   ├── EricksonLopez.Result.Serialization.Generators.Tests/ # Source generator tests
│   ├── EricksonLopez.Result.Analyzers.Tests/         # Roslyn analyzer verification tests
│   ├── EricksonLopez.Result.Testing.Tests/           # Test assertions unit tests
│   ├── EricksonLopez.Result.Testing.XUnit.Tests/     # xUnit assertion tests
│   ├── EricksonLopez.Result.Testing.NUnit.Tests/     # NUnit assertion tests
│   └── EricksonLopez.Result.AotSmokeTest/            # NativeAOT publish smoke test app
├── samples/
│   └── EricksonLopez.Result.Showcase/                # Unified progressive showcase (Levels 00–11, 34 example modules)
├── benchmarks/
│   └── EricksonLopez.Result.Benchmarks/              # BenchmarkDotNet performance benchmarks
├── docs/                                             # Technical architecture & guides
│   ├── adr/                                          # Architectural Decision Records (ADR-001–027)
│   ├── analysis/                                     # Allocation & memory analysis
│   ├── community/                                    # Community discussion templates
│   └── showcase/                                     # Step-by-step interactive showcase (Levels 00–11)
└── .github/
    └── workflows/                                    # CI, build, publish, AOT, mutation, benchmarks
```

### Building the Project

Run the following command from the repository root:

```bash
dotnet build EricksonLopez.Result.slnx
```

### Running Tests

Execute all unit and integration tests:

```bash
dotnet test EricksonLopez.Result.slnx --configuration Release
```

### Running Mutation Tests (Local)

Mutation testing runs Stryker.NET against the core package. Execute from the repository root:

```bash
# Install Stryker globally (first time only)
dotnet tool install --global dotnet-stryker

# Run Stryker against the core package (config loaded from stryker-config.json at root)
dotnet stryker \
  --project EricksonLopez.Result.csproj \
  --test-project tests/EricksonLopez.Result.Tests/EricksonLopez.Result.Tests.csproj \
  --config-file stryker-config.json

# Run Stryker against a specific subsystem using its dedicated root configuration profile:
dotnet stryker --config-file stryker-aspnetcore-config.json
dotnet stryker --config-file stryker-mediatr-config.json
dotnet stryker --config-file stryker-efcore-config.json
```

> **Note:** All 20 production packages have dedicated `stryker-*-config.json` configuration profiles at the repository root. Stryker exits with code 1 if the mutation score drops below `break: 95` (see [`docs/mutation-score.md`](docs/mutation-score.md)).

### Running NativeAOT Smoke Tests

The AOT smoke test validates NativeAOT-compatible packages:

```bash
# Requires .NET 10.0 LTS SDK and clang/lld on Linux
dotnet publish tests/EricksonLopez.Result.AotSmokeTest/EricksonLopez.Result.AotSmokeTest.csproj \
  --configuration Release \
  --runtime linux-x64 \
  --self-contained \
  -p:TreatWarningsAsErrors=true \
  -p:IlcTreatWarningsAsErrors=true
```

### Running Benchmarks (Local)

Benchmarks are run via BenchmarkDotNet. Run from the repository root:

```bash
dotnet run --project benchmarks/EricksonLopez.Result.Benchmarks/EricksonLopez.Result.Benchmarks.csproj \
  --configuration Release --framework net10.0 -- \
  --filter "*" --job short --runtimes net10.0
```

> Benchmark baseline expectations are stored in `benchmarks/results/baseline.json` (`231` measured entries) alongside committed Markdown/CSV reports in `benchmarks/results/results/` and `BenchmarkDotNet.Artifacts/results/`.

---

## 🔑 Strong Name Signing

All assemblies are strong-name signed. The repository includes the 160-byte `RSA1` public key blob (`EricksonLopez.Result.snk`) and builds with `<PublicSign>true</PublicSign>` by default so contributors can compile and run tests locally without the private key. Full RSA signing (`PublicSign=false`) occurs exclusively in `.github/workflows/publish.yml` via the `SNK_KEY` secret.

---

## 💡 How to Contribute

### 1. Reporting Bugs

Before creating a bug report, check the [issue tracker](https://github.com/ericksonlopezf/dotnet-result/issues). When reporting a bug, please provide:
- A clear, descriptive title.
- Steps to reproduce.
- Target framework version (`net10.0` or `netstandard2.0` for analyzers/generators).
- Expected vs actual behavior.
- Minimal reproduction sample.

### 2. Suggesting Features

Before submitting a PR for a major feature or new package, please open a [Discussion](https://github.com/ericksonlopezf/dotnet-result/discussions) to discuss the design first.

### 3. Pull Request Guidelines

1. **Fork & Branch**: Create a feature branch off of `main` (e.g., `feat/add-analyzer` or `fix/error-traceid`).
2. **Coding Standards**:
   - Follow standard C# code formatting conventions (enforced via `.editorconfig` and `TreatWarningsAsErrors=true`).
   - Enforce `<ImplicitUsings>disable</ImplicitUsings>`, `<Nullable>enable</Nullable>`, and strictly one top-level type (`Count == 1`) per `.cs` file in `src/`.
   - All public APIs must include English XML documentation comments (`/// <summary>`, `CS1591 = 0`).
   - Use unaccented ASCII `Erickson Lopez` in company/author/copyright metadata and keep 100% of code, comments, and docs in English.
   - Prefer `readonly struct` for performance value types and maintain zero heap allocation guarantees for happy paths and `TState` monadic operators.
   - Run `./scripts/verify-compliance.ps1` and `dotnet run --project samples/EricksonLopez.Result.Showcase/EricksonLopez.Result.Showcase.csproj -c Release -- --all` before opening a PR.
3. **Commit Message Format (Conventional Commits — required)**:
   This repository uses [Conventional Commits](https://www.conventionalcommits.org) to automate SemVer bumps and CHANGELOG generation via Release Please. Every commit **must** follow this format:

   ```
   <type>(<scope>): <short description>
   ```

   | Type | Effect on version | Example |
   |---|---|---|
   | `feat` | MINOR bump | `feat(core): add ErrorBuilder.WithCorrelationId()` |
   | `fix` | PATCH bump | `fix(aspnetcore): correct freeze guard in ResultHttpOptions` |
   | `feat!` or `BREAKING CHANGE:` | MAJOR bump | `feat!: remove deprecated Result.Switch()` |
   | `perf` | PATCH bump | `perf(core): avoid allocating Error[] in Combine()` |
   | `docs` | no bump | `docs: update ADR-016 with C# 13 note` |
   | `chore` | no bump | `chore(deps): bump FluentValidation from 11.9 to 11.11` |
   | `refactor` | no bump | `refactor(serialization): simplify converter factory` |
   | `test` | no bump | `test: add freeze guard post-first-request assertions` |

4. **Test Conventions (Roy Osherove Pattern — ADR-017)**:
   - Ensure all new functionality or bug fixes have corresponding unit tests.
   - Adopt the `Method_Scenario_Result` naming convention (e.g., `Create_WhenInvalidInput_ReturnsValidationFailure`).
   - Do not include `// Arrange`, `// Act`, `// Assert` or `/// <summary>` in test methods.
   - Document bug fixes with `// Regression (Issue #XXX):`.

---

## 📄 License

By contributing to this repository, you agree that your contributions will be licensed under the project's [MIT License](LICENSE).
