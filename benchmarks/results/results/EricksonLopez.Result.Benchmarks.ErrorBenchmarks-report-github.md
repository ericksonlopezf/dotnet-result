```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.31GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4


```
| Method                  | Job       | Runtime   | Mean      | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |---------- |---------- |----------:|------:|-------:|----------:|------------:|
| Builder_Simple          | .NET 10.0 | .NET 10.0 |  18.07 ns |  0.82 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 10.0 | .NET 10.0 |  18.62 ns |  0.85 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 10.0 | .NET 10.0 |  18.96 ns |  0.86 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 8.0  | .NET 8.0  |  21.95 ns |  1.00 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 8.0  | .NET 8.0  |  22.18 ns |  1.01 | 0.0062 |     104 B |        1.00 |
| Factory_Failure         | .NET 9.0  | .NET 9.0  |  22.74 ns |  1.04 | 0.0062 |     104 B |        1.00 |
| Factory_Validation      | .NET 9.0  | .NET 9.0  |  23.37 ns |  1.07 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 8.0  | .NET 8.0  |  27.39 ns |  1.25 | 0.0062 |     104 B |        1.00 |
| Builder_Simple          | .NET 9.0  | .NET 9.0  |  31.97 ns |  1.46 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 10.0 | .NET 10.0 |  36.70 ns |  1.67 | 0.0124 |     208 B |        2.00 |
| Error_GetHashCode       | .NET 10.0 | .NET 10.0 |  40.71 ns |  1.86 | 0.0062 |     104 B |        1.00 |
| Error_GetHashCode       | .NET 9.0  | .NET 9.0  |  40.72 ns |  1.86 | 0.0062 |     104 B |        1.00 |
| Error_GetHashCode       | .NET 8.0  | .NET 8.0  |  41.15 ns |  1.88 | 0.0062 |     104 B |        1.00 |
| Error_Equality          | .NET 8.0  | .NET 8.0  |  46.35 ns |  2.11 | 0.0124 |     208 B |        2.00 |
| Error_Equality          | .NET 9.0  | .NET 9.0  |  46.49 ns |  2.12 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 10.0 | .NET 10.0 |  48.90 ns |  2.23 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_5         | .NET 9.0  | .NET 9.0  |  95.52 ns |  4.36 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_7         | .NET 10.0 | .NET 10.0 | 108.55 ns |  4.95 | 0.0224 |     376 B |        3.62 |
| Builder_Full            | .NET 10.0 | .NET 10.0 | 113.43 ns |  5.17 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_5         | .NET 8.0  | .NET 8.0  | 122.04 ns |  5.56 | 0.0124 |     208 B |        2.00 |
| Builder_Chain_7         | .NET 9.0  | .NET 9.0  | 183.56 ns |  8.37 | 0.0224 |     376 B |        3.62 |
| Builder_Full            | .NET 9.0  | .NET 9.0  | 192.58 ns |  8.78 | 0.0224 |     376 B |        3.62 |
| Builder_WithMetadata_3  | .NET 10.0 | .NET 10.0 | 216.30 ns |  9.86 | 0.0324 |     544 B |        5.23 |
| Builder_Full            | .NET 8.0  | .NET 8.0  | 242.63 ns | 11.06 | 0.0224 |     376 B |        3.62 |
| Builder_Chain_7         | .NET 8.0  | .NET 8.0  | 243.67 ns | 11.11 | 0.0224 |     376 B |        3.62 |
| WithMetadata_Chain_3    | .NET 10.0 | .NET 10.0 | 261.94 ns | 11.94 | 0.0520 |     872 B |        8.38 |
| Builder_WithMetadata_3  | .NET 9.0  | .NET 9.0  | 266.31 ns | 12.14 | 0.0324 |     544 B |        5.23 |
| Builder_BatchMetadata_5 | .NET 10.0 | .NET 10.0 | 321.92 ns | 14.68 | 0.0310 |     520 B |        5.00 |
| WithMetadata_Chain_3    | .NET 9.0  | .NET 9.0  | 363.28 ns | 16.57 | 0.0548 |     920 B |        8.85 |
| Builder_BatchMetadata_5 | .NET 9.0  | .NET 9.0  | 402.63 ns | 18.36 | 0.0310 |     520 B |        5.00 |
| Builder_WithMetadata_3  | .NET 8.0  | .NET 8.0  | 413.42 ns | 18.85 | 0.0362 |     608 B |        5.85 |
| WithMetadata_Chain_3    | .NET 8.0  | .NET 8.0  | 435.59 ns | 19.86 | 0.0648 |    1088 B |       10.46 |
| Builder_BatchMetadata_5 | .NET 8.0  | .NET 8.0  | 474.71 ns | 21.65 | 0.0305 |     520 B |        5.00 |
| Builder_Chain_10        | .NET 9.0  | .NET 9.0  | 509.60 ns | 23.24 | 0.0601 |    1008 B |        9.69 |
| Builder_Chain_10        | .NET 10.0 | .NET 10.0 | 513.77 ns | 23.43 | 0.0677 |    1136 B |       10.92 |
| Builder_Chain_10        | .NET 8.0  | .NET 8.0  | 852.63 ns | 38.88 | 0.0677 |    1136 B |       10.92 |
