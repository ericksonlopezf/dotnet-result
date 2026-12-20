```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                       | Job       | Runtime   | FieldCount | Mean       | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |---------- |---------- |----------- |-----------:|------:|-------:|----------:|------------:|
| ValidateAll_AllSuccess       | .NET 9.0  | .NET 9.0  | 4          |   5.322 ns |  0.68 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 10.0 | .NET 10.0 | 4          |   5.796 ns |  0.74 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 8.0  | .NET 8.0  | 4          |   7.825 ns |  1.00 |      - |         - |          NA |
| ValidateAll_OneFailure       | .NET 10.0 | .NET 10.0 | 4          |  36.319 ns |  4.64 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 9.0  | .NET 9.0  | 4          |  36.410 ns |  4.65 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 8.0  | .NET 8.0  | 4          |  47.702 ns |  6.10 | 0.0086 |     144 B |          NA |
| ValidateAll_MultipleFailures | .NET 9.0  | .NET 9.0  | 4          | 141.487 ns | 18.09 | 0.0329 |     552 B |          NA |
| ValidateAll_MultipleFailures | .NET 10.0 | .NET 10.0 | 4          | 169.036 ns | 21.61 | 0.0329 |     552 B |          NA |
| ValidateAll_MultipleFailures | .NET 8.0  | .NET 8.0  | 4          | 180.823 ns | 23.11 | 0.0329 |     552 B |          NA |
|                              |           |           |            |            |       |        |           |             |
| ValidateAll_AllSuccess       | .NET 9.0  | .NET 9.0  | 10         |   7.477 ns |  0.68 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 10.0 | .NET 10.0 | 10         |   9.021 ns |  0.82 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 8.0  | .NET 8.0  | 10         |  10.982 ns |  1.00 |      - |         - |          NA |
| ValidateAll_OneFailure       | .NET 9.0  | .NET 9.0  | 10         |  41.024 ns |  3.74 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 10.0 | .NET 10.0 | 10         |  43.966 ns |  4.01 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 8.0  | .NET 8.0  | 10         |  59.212 ns |  5.39 | 0.0086 |     144 B |          NA |
| ValidateAll_MultipleFailures | .NET 9.0  | .NET 9.0  | 10         | 282.569 ns | 25.74 | 0.0615 |    1032 B |          NA |
| ValidateAll_MultipleFailures | .NET 10.0 | .NET 10.0 | 10         | 290.297 ns | 26.45 | 0.0615 |    1032 B |          NA |
| ValidateAll_MultipleFailures | .NET 8.0  | .NET 8.0  | 10         | 350.070 ns | 31.89 | 0.0615 |    1032 B |          NA |
