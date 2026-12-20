```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4

RatioSD=?  

```
| Method                   | Job       | Runtime   | Mean        | Median      | Ratio | Allocated | Alloc Ratio |
|------------------------- |---------- |---------- |------------:|------------:|------:|----------:|------------:|
| Failure_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0000 ns |   0.0000 ns |     ? |         - |           ? |
| Success_String           | .NET 9.0  | .NET 9.0  |   0.0000 ns |   0.0000 ns |     ? |         - |           ? |
| Success_Int              | .NET 10.0 | .NET 10.0 |   0.0001 ns |   0.0000 ns |     ? |         - |           ? |
| Success_NonGeneric       | .NET 9.0  | .NET 9.0  |   0.0004 ns |   0.0000 ns |     ? |         - |           ? |
| Success_String           | .NET 10.0 | .NET 10.0 |   0.0021 ns |   0.0000 ns |     ? |         - |           ? |
| Failure_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0022 ns |   0.0000 ns |     ? |         - |           ? |
| Success_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0026 ns |   0.0000 ns |     ? |         - |           ? |
| Success_String           | .NET 8.0  | .NET 8.0  |   0.0027 ns |   0.0023 ns |     ? |         - |           ? |
| Failure_Int              | .NET 10.0 | .NET 10.0 |   0.0029 ns |   0.0028 ns |     ? |         - |           ? |
| ImplicitConversion_Value | .NET 10.0 | .NET 10.0 |   0.0041 ns |   0.0008 ns |     ? |         - |           ? |
| ImplicitConversion_Error | .NET 10.0 | .NET 10.0 |   0.0044 ns |   0.0043 ns |     ? |         - |           ? |
| Failure_NonGeneric       | .NET 9.0  | .NET 9.0  |   0.0239 ns |   0.0246 ns |     ? |         - |           ? |
| Success_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0516 ns |   0.0537 ns |     ? |         - |           ? |
| ImplicitConversion_Error | .NET 9.0  | .NET 9.0  |   2.7017 ns |   2.6938 ns |     ? |         - |           ? |
| ImplicitConversion_Value | .NET 9.0  | .NET 9.0  |   2.7039 ns |   2.7017 ns |     ? |         - |           ? |
| Success_Int              | .NET 9.0  | .NET 9.0  |   2.7191 ns |   2.7115 ns |     ? |         - |           ? |
| Failure_Int              | .NET 9.0  | .NET 9.0  |   2.7571 ns |   2.7613 ns |     ? |         - |           ? |
| ImplicitConversion_Error | .NET 8.0  | .NET 8.0  |   2.8986 ns |   2.8931 ns |     ? |         - |           ? |
| Success_Int              | .NET 8.0  | .NET 8.0  |   2.9168 ns |   2.9165 ns |     ? |         - |           ? |
| Failure_Int              | .NET 8.0  | .NET 8.0  |   2.9238 ns |   2.9079 ns |     ? |         - |           ? |
| ImplicitConversion_Value | .NET 8.0  | .NET 8.0  |   2.9301 ns |   2.9083 ns |     ? |         - |           ? |
| Success_Guid             | .NET 9.0  | .NET 9.0  | 462.3185 ns | 461.5752 ns |     ? |         - |           ? |
| Success_Guid             | .NET 8.0  | .NET 8.0  | 497.1361 ns | 497.2992 ns |     ? |         - |           ? |
| Success_Guid             | .NET 10.0 | .NET 10.0 | 501.6062 ns | 500.5228 ns |     ? |         - |           ? |
