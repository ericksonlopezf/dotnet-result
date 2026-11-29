```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                       | Job       | Runtime   | FieldCount | Mean       | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |---------- |---------- |----------- |-----------:|------:|-------:|----------:|------------:|
| ValidateAll_AllSuccess       | .NET 9.0  | .NET 9.0  | 4          |   7.070 ns |  0.62 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 10.0 | .NET 10.0 | 4          |  10.877 ns |  0.95 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 8.0  | .NET 8.0  | 4          |  11.434 ns |  1.00 |      - |         - |          NA |
| ValidateAll_OneFailure       | .NET 9.0  | .NET 9.0  | 4          |  52.043 ns |  4.55 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 10.0 | .NET 10.0 | 4          |  61.061 ns |  5.34 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 8.0  | .NET 8.0  | 4          |  82.478 ns |  7.21 | 0.0086 |     144 B |          NA |
| ValidateAll_MultipleFailures | .NET 9.0  | .NET 9.0  | 4          | 227.662 ns | 19.91 | 0.0329 |     552 B |          NA |
| ValidateAll_MultipleFailures | .NET 10.0 | .NET 10.0 | 4          | 252.004 ns | 22.04 | 0.0329 |     552 B |          NA |
| ValidateAll_MultipleFailures | .NET 8.0  | .NET 8.0  | 4          | 309.565 ns | 27.08 | 0.0329 |     552 B |          NA |
|                              |           |           |            |            |       |        |           |             |
| ValidateAll_AllSuccess       | .NET 9.0  | .NET 9.0  | 10         |  11.147 ns |  0.75 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 8.0  | .NET 8.0  | 10         |  14.952 ns |  1.00 |      - |         - |          NA |
| ValidateAll_AllSuccess       | .NET 10.0 | .NET 10.0 | 10         |  16.052 ns |  1.07 |      - |         - |          NA |
| ValidateAll_OneFailure       | .NET 9.0  | .NET 9.0  | 10         |  57.933 ns |  3.87 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 10.0 | .NET 10.0 | 10         |  66.334 ns |  4.44 | 0.0086 |     144 B |          NA |
| ValidateAll_OneFailure       | .NET 8.0  | .NET 8.0  | 10         |  93.565 ns |  6.26 | 0.0086 |     144 B |          NA |
| ValidateAll_MultipleFailures | .NET 9.0  | .NET 9.0  | 10         | 382.788 ns | 25.60 | 0.0615 |    1032 B |          NA |
| ValidateAll_MultipleFailures | .NET 10.0 | .NET 10.0 | 10         | 405.366 ns | 27.11 | 0.0615 |    1032 B |          NA |
| ValidateAll_MultipleFailures | .NET 8.0  | .NET 8.0  | 10         | 549.986 ns | 36.78 | 0.0610 |    1032 B |          NA |
