```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                  | Job       | Runtime   | Mean      | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |---------- |---------- |----------:|------:|-------:|----------:|------------:|
| Builder_Simple          | .NET 10.0 | .NET 10.0 |  17.16 ns |  0.84 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 10.0 | .NET 10.0 |  17.85 ns |  0.87 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 10.0 | .NET 10.0 |  19.28 ns |  0.94 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 9.0  | .NET 9.0  |  20.12 ns |  0.98 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 8.0  | .NET 8.0  |  20.46 ns |  1.00 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 8.0  | .NET 8.0  |  20.48 ns |  1.00 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 9.0  | .NET 9.0  |  21.02 ns |  1.03 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 8.0  | .NET 8.0  |  26.20 ns |  1.28 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 9.0  | .NET 9.0  |  28.23 ns |  1.38 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 10.0 | .NET 10.0 |  35.45 ns |  1.73 | 0.0124 |     208 B |        2.00 |
| Error_GetHashCode       | .NET 9.0  | .NET 9.0  |  35.95 ns |  1.76 | 0.0062 |     104 B |        1.00 |
| Error_GetHashCode       | .NET 8.0  | .NET 8.0  |  36.30 ns |  1.77 | 0.0062 |     104 B |        1.00 |
| Error_GetHashCode       | .NET 10.0 | .NET 10.0 |  37.65 ns |  1.84 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 9.0  | .NET 9.0  |  40.09 ns |  1.96 | 0.0124 |     208 B |        2.00 |
| Error_Equality          | .NET 8.0  | .NET 8.0  |  41.29 ns |  2.02 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 10.0 | .NET 10.0 |  49.58 ns |  2.42 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 9.0  | .NET 9.0  |  86.71 ns |  4.23 | 0.0124 |     208 B |        2.00 |
| Builder_Full            | .NET 10.0 | .NET 10.0 | 102.53 ns |  5.01 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_7         | .NET 10.0 | .NET 10.0 | 103.90 ns |  5.07 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_5         | .NET 8.0  | .NET 8.0  | 116.56 ns |  5.69 | 0.0124 |     208 B |        2.00 |
| Builder_Full            | .NET 9.0  | .NET 9.0  | 165.56 ns |  8.09 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_7         | .NET 9.0  | .NET 9.0  | 166.78 ns |  8.15 | 0.0224 |     376 B |        3.62 |
| Builder_WithMetadata_3  | .NET 10.0 | .NET 10.0 | 195.42 ns |  9.54 | 0.0324 |     544 B |        5.23 |
| Builder_Chain_7         | .NET 8.0  | .NET 8.0  | 219.43 ns | 10.72 | 0.0224 |     376 B |        3.62 |
| Builder_Full            | .NET 8.0  | .NET 8.0  | 233.13 ns | 11.39 | 0.0224 |     376 B |        3.62 |
| Builder_WithMetadata_3  | .NET 9.0  | .NET 9.0  | 233.20 ns | 11.39 | 0.0324 |     544 B |        5.23 |
| Builder_BatchMetadata_5 | .NET 10.0 | .NET 10.0 | 253.24 ns | 12.37 | 0.0310 |     520 B |        5.00 |
| WithMetadata_Chain_3    | .NET 10.0 | .NET 10.0 | 267.09 ns | 13.04 | 0.0520 |     872 B |        8.38 |
| WithMetadata_Chain_3    | .NET 9.0  | .NET 9.0  | 285.21 ns | 13.93 | 0.0510 |     856 B |        8.23 |
| WithMetadata_Chain_3    | .NET 8.0  | .NET 8.0  | 327.62 ns | 16.00 | 0.0610 |    1024 B |        9.85 |
| Builder_BatchMetadata_5 | .NET 9.0  | .NET 9.0  | 370.14 ns | 18.08 | 0.0310 |     520 B |        5.00 |
| Builder_WithMetadata_3  | .NET 8.0  | .NET 8.0  | 378.11 ns | 18.47 | 0.0362 |     608 B |        5.85 |
| Builder_Chain_10        | .NET 9.0  | .NET 9.0  | 504.04 ns | 24.62 | 0.0639 |    1072 B |       10.31 |
| Builder_Chain_10        | .NET 10.0 | .NET 10.0 | 538.14 ns | 26.28 | 0.0677 |    1136 B |       10.92 |
| Builder_Chain_10        | .NET 8.0  | .NET 8.0  | 740.34 ns | 36.15 | 0.0639 |    1072 B |       10.31 |
| Builder_BatchMetadata_5 | .NET 8.0  | .NET 8.0  | 783.08 ns | 38.24 | 0.0310 |     520 B |        5.00 |
