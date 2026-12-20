```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  ShortRun  : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4


```
| Method                                    | Job       | Runtime   | IterationCount | LaunchCount | WarmupCount | TypesCount | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |---------- |---------- |--------------- |------------ |------------ |----------- |-----------:|------------:|----------:|------:|--------:|--------:|--------:|----------:|------------:|
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **10**         |   **694.8 μs** |    **12.26 μs** |  **12.04 μs** |  **1.07** |    **0.03** |  **2.9297** |  **1.9531** |  **51.91 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 10         |   650.0 μs |    12.55 μs |  13.43 μs |  1.00 |    0.03 |  2.9297 |  1.9531 |   51.9 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 10         |   572.9 μs |     8.77 μs |   7.32 μs |  0.88 |    0.02 |  2.9297 |  1.9531 |   51.9 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 10         |   708.4 μs |   197.82 μs |  10.84 μs |  1.09 |    0.03 |  2.9297 |  1.9531 |  52.25 KB |        1.01 |
|                                           |           |           |                |             |             |            |            |             |           |       |         |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **25**         | **1,678.6 μs** |    **28.73 μs** |  **26.88 μs** |  **1.06** |    **0.03** |  **7.8125** |  **3.9063** | **130.99 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 25         | 1,591.0 μs |    30.74 μs |  34.17 μs |  1.00 |    0.03 |  7.8125 |  3.9063 | 131.13 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 25         | 1,382.8 μs |    20.07 μs |  17.79 μs |  0.87 |    0.02 |  7.8125 |  5.8594 | 130.95 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 25         | 1,666.3 μs |   846.17 μs |  46.38 μs |  1.05 |    0.03 |  7.8125 |  3.9063 |  130.8 KB |        1.00 |
|                                           |           |           |                |             |             |            |            |             |           |       |         |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **50**         | **3,431.6 μs** |    **66.16 μs** |  **64.98 μs** |  **1.05** |    **0.03** | **15.6250** |  **7.8125** | **266.74 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 50         | 3,284.3 μs |    62.98 μs |  64.67 μs |  1.00 |    0.03 | 15.6250 |  7.8125 | 266.99 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 50         | 2,784.3 μs |    33.90 μs |  30.05 μs |  0.85 |    0.02 | 15.6250 | 11.7188 | 266.69 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 50         | 3,612.2 μs | 4,408.18 μs | 241.63 μs |  1.10 |    0.06 | 15.6250 |  7.8125 | 266.62 KB |        1.00 |
