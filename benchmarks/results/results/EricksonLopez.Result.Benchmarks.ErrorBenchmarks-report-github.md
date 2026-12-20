```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                  | Job       | Runtime   | Mean      | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |---------- |---------- |----------:|------:|-------:|----------:|------------:|
| Factory_Failure         | .NET 10.0 | .NET 10.0 |  13.24 ns |  0.94 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 9.0  | .NET 9.0  |  13.31 ns |  0.94 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 9.0  | .NET 9.0  |  13.41 ns |  0.95 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 10.0 | .NET 10.0 |  13.41 ns |  0.95 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 10.0 | .NET 10.0 |  13.43 ns |  0.95 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 8.0  | .NET 8.0  |  13.45 ns |  0.95 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 8.0  | .NET 8.0  |  14.16 ns |  1.00 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 8.0  | .NET 8.0  |  18.32 ns |  1.29 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 9.0  | .NET 9.0  |  19.11 ns |  1.35 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 10.0 | .NET 10.0 |  25.53 ns |  1.80 | 0.0124 |     208 B |        2.00 |
| Error_GetHashCode       | .NET 8.0  | .NET 8.0  |  25.57 ns |  1.81 | 0.0062 |     104 B |        1.00 |
| Error_GetHashCode       | .NET 10.0 | .NET 10.0 |  25.68 ns |  1.81 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 9.0  | .NET 9.0  |  25.69 ns |  1.81 | 0.0124 |     208 B |        2.00 |
| Error_GetHashCode       | .NET 9.0  | .NET 9.0  |  26.04 ns |  1.84 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 8.0  | .NET 8.0  |  26.48 ns |  1.87 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 10.0 | .NET 10.0 |  35.60 ns |  2.51 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 9.0  | .NET 9.0  |  61.60 ns |  4.35 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_7         | .NET 10.0 | .NET 10.0 |  71.83 ns |  5.07 | 0.0224 |     376 B |        3.62 |
| Builder_Full            | .NET 10.0 | .NET 10.0 |  73.94 ns |  5.22 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_5         | .NET 8.0  | .NET 8.0  |  74.22 ns |  5.24 | 0.0124 |     208 B |        2.00 |
| Builder_Full            | .NET 9.0  | .NET 9.0  | 110.63 ns |  7.81 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_7         | .NET 9.0  | .NET 9.0  | 116.03 ns |  8.20 | 0.0224 |     376 B |        3.62 |
| Builder_Full            | .NET 8.0  | .NET 8.0  | 139.25 ns |  9.84 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_7         | .NET 8.0  | .NET 8.0  | 143.08 ns | 10.11 | 0.0224 |     376 B |        3.62 |
| Builder_WithMetadata_3  | .NET 10.0 | .NET 10.0 | 143.71 ns | 10.15 | 0.0324 |     544 B |        5.23 |
| WithMetadata_Chain_3    | .NET 10.0 | .NET 10.0 | 156.08 ns | 11.03 | 0.0482 |     808 B |        7.77 |
| Builder_WithMetadata_3  | .NET 9.0  | .NET 9.0  | 163.79 ns | 11.57 | 0.0324 |     544 B |        5.23 |
| Builder_BatchMetadata_5 | .NET 10.0 | .NET 10.0 | 195.81 ns | 13.83 | 0.0310 |     520 B |        5.00 |
| WithMetadata_Chain_3    | .NET 9.0  | .NET 9.0  | 213.74 ns | 15.10 | 0.0548 |     920 B |        8.85 |
| Builder_BatchMetadata_5 | .NET 9.0  | .NET 9.0  | 214.92 ns | 15.18 | 0.0310 |     520 B |        5.00 |
| Builder_WithMetadata_3  | .NET 8.0  | .NET 8.0  | 233.89 ns | 16.52 | 0.0362 |     608 B |        5.85 |
| WithMetadata_Chain_3    | .NET 8.0  | .NET 8.0  | 248.61 ns | 17.56 | 0.0648 |    1088 B |       10.46 |
| Builder_BatchMetadata_5 | .NET 8.0  | .NET 8.0  | 283.20 ns | 20.00 | 0.0310 |     520 B |        5.00 |
| Builder_Chain_10        | .NET 10.0 | .NET 10.0 | 298.44 ns | 21.08 | 0.0639 |    1072 B |       10.31 |
| Builder_Chain_10        | .NET 9.0  | .NET 9.0  | 327.93 ns | 23.16 | 0.0639 |    1072 B |       10.31 |
| Builder_Chain_10        | .NET 8.0  | .NET 8.0  | 427.84 ns | 30.22 | 0.0601 |    1008 B |        9.69 |
