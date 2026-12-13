```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.31GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  ShortRun  : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4


```
| Method                                    | Job       | Runtime   | IterationCount | LaunchCount | WarmupCount | TypesCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|------------------------------------------ |---------- |---------- |--------------- |------------ |------------ |----------- |---------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **10**         | **1.593 ms** | **0.0067 ms** | **0.0056 ms** |  **1.10** |    **0.01** |       **-** |  **51.75 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 10         | 1.444 ms | 0.0155 ms | 0.0145 ms |  1.00 |    0.01 |  1.9531 |  51.83 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 10         | 1.383 ms | 0.0172 ms | 0.0161 ms |  0.96 |    0.01 |  1.9531 |  51.83 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 10         | 1.606 ms | 0.3610 ms | 0.0198 ms |  1.11 |    0.02 |  1.9531 |  51.76 KB |        1.00 |
|                                           |           |           |                |             |             |            |          |           |           |       |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **25**         | **4.149 ms** | **0.0525 ms** | **0.0491 ms** |  **1.14** |    **0.02** |  **7.8125** | **130.61 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 25         | 3.638 ms | 0.0292 ms | 0.0259 ms |  1.00 |    0.01 |  7.8125 | 130.89 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 25         | 3.453 ms | 0.0523 ms | 0.0489 ms |  0.95 |    0.01 |  7.8125 | 131.31 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 25         | 4.083 ms | 0.7867 ms | 0.0431 ms |  1.12 |    0.01 |  7.8125 | 130.89 KB |        1.00 |
|                                           |           |           |                |             |             |            |          |           |           |       |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **50**         | **8.742 ms** | **0.1322 ms** | **0.1172 ms** |  **1.16** |    **0.02** | **15.6250** | **267.64 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 50         | 7.545 ms | 0.1168 ms | 0.1093 ms |  1.00 |    0.02 | 15.6250 | 267.19 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 50         | 7.175 ms | 0.0662 ms | 0.0587 ms |  0.95 |    0.02 | 15.6250 | 267.58 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 50         | 8.476 ms | 3.6144 ms | 0.1981 ms |  1.12 |    0.03 | 15.6250 | 267.36 KB |        1.00 |
