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
| Builder_Simple          | .NET 10.0 | .NET 10.0 |  17.80 ns |  0.84 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 10.0 | .NET 10.0 |  18.21 ns |  0.86 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 10.0 | .NET 10.0 |  18.47 ns |  0.87 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 9.0  | .NET 9.0  |  21.15 ns |  0.99 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 8.0  | .NET 8.0  |  21.28 ns |  1.00 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 9.0  | .NET 9.0  |  21.78 ns |  1.02 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 8.0  | .NET 8.0  |  24.10 ns |  1.13 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 8.0  | .NET 8.0  |  26.89 ns |  1.26 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 9.0  | .NET 9.0  |  28.90 ns |  1.36 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 10.0 | .NET 10.0 |  36.65 ns |  1.72 | 0.0124 |     208 B |        2.00 |
| Error_GetHashCode       | .NET 9.0  | .NET 9.0  |  36.90 ns |  1.73 | 0.0062 |     104 B |        1.00 |
| Error_GetHashCode       | .NET 8.0  | .NET 8.0  |  37.22 ns |  1.75 | 0.0062 |     104 B |        1.00 |
| Error_GetHashCode       | .NET 10.0 | .NET 10.0 |  39.41 ns |  1.85 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 9.0  | .NET 9.0  |  41.96 ns |  1.97 | 0.0124 |     208 B |        2.00 |
| Error_Equality          | .NET 8.0  | .NET 8.0  |  42.39 ns |  1.99 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 10.0 | .NET 10.0 |  50.17 ns |  2.36 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 9.0  | .NET 9.0  |  88.74 ns |  4.17 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_7         | .NET 10.0 | .NET 10.0 | 107.00 ns |  5.03 | 0.0224 |     376 B |        3.62 |
| Builder_Full            | .NET 10.0 | .NET 10.0 | 107.47 ns |  5.05 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_5         | .NET 8.0  | .NET 8.0  | 116.06 ns |  5.45 | 0.0124 |     208 B |        2.00 |
| Builder_Full            | .NET 9.0  | .NET 9.0  | 172.29 ns |  8.10 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_7         | .NET 9.0  | .NET 9.0  | 174.37 ns |  8.19 | 0.0224 |     376 B |        3.62 |
| Builder_Full            | .NET 8.0  | .NET 8.0  | 221.09 ns | 10.39 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_7         | .NET 8.0  | .NET 8.0  | 229.96 ns | 10.81 | 0.0224 |     376 B |        3.62 |
| Builder_WithMetadata_3  | .NET 10.0 | .NET 10.0 | 238.46 ns | 11.21 | 0.0362 |     608 B |        5.85 |
| WithMetadata_Chain_3    | .NET 10.0 | .NET 10.0 | 251.20 ns | 11.80 | 0.0520 |     872 B |        8.38 |
| Builder_BatchMetadata_5 | .NET 10.0 | .NET 10.0 | 286.79 ns | 13.48 | 0.0310 |     520 B |        5.00 |
| Builder_WithMetadata_3  | .NET 9.0  | .NET 9.0  | 293.94 ns | 13.81 | 0.0362 |     608 B |        5.85 |
| Builder_WithMetadata_3  | .NET 8.0  | .NET 8.0  | 323.34 ns | 15.19 | 0.0324 |     544 B |        5.23 |
| WithMetadata_Chain_3    | .NET 9.0  | .NET 9.0  | 338.96 ns | 15.93 | 0.0548 |     920 B |        8.85 |
| Builder_BatchMetadata_5 | .NET 9.0  | .NET 9.0  | 355.28 ns | 16.70 | 0.0310 |     520 B |        5.00 |
| WithMetadata_Chain_3    | .NET 8.0  | .NET 8.0  | 385.07 ns | 18.10 | 0.0648 |    1088 B |       10.46 |
| Builder_BatchMetadata_5 | .NET 8.0  | .NET 8.0  | 411.18 ns | 19.32 | 0.0310 |     520 B |        5.00 |
| Builder_Chain_10        | .NET 10.0 | .NET 10.0 | 457.82 ns | 21.51 | 0.0639 |    1072 B |       10.31 |
| Builder_Chain_10        | .NET 9.0  | .NET 9.0  | 479.55 ns | 22.54 | 0.0601 |    1008 B |        9.69 |
| Builder_Chain_10        | .NET 8.0  | .NET 8.0  | 741.43 ns | 34.84 | 0.0639 |    1072 B |       10.31 |
