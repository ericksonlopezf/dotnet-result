```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  ShortRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4


```
| Method                                    | Job       | Runtime   | IterationCount | LaunchCount | WarmupCount | TypesCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|------------------------------------------ |---------- |---------- |--------------- |------------ |------------ |----------- |---------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **10**         | **1.447 ms** | **0.0046 ms** | **0.0041 ms** |  **1.12** |    **0.00** |  **1.9531** |  **51.83 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 10         | 1.286 ms | 0.0021 ms | 0.0017 ms |  1.00 |    0.00 |  1.9531 |  51.97 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 10         | 1.231 ms | 0.0051 ms | 0.0047 ms |  0.96 |    0.00 |  1.9531 |  51.83 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 10         | 1.447 ms | 0.0581 ms | 0.0032 ms |  1.13 |    0.00 |  1.9531 |  51.76 KB |        1.00 |
|                                           |           |           |                |             |             |            |          |           |           |       |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **25**         | **3.703 ms** | **0.0249 ms** | **0.0208 ms** |  **1.15** |    **0.01** |  **7.8125** | **131.17 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 25         | 3.212 ms | 0.0121 ms | 0.0101 ms |  1.00 |    0.00 |  7.8125 | 130.94 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 25         | 3.092 ms | 0.0505 ms | 0.0581 ms |  0.96 |    0.02 |  7.8125 | 131.08 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 25         | 3.723 ms | 0.9222 ms | 0.0505 ms |  1.16 |    0.01 |  7.8125 | 130.75 KB |        1.00 |
|                                           |           |           |                |             |             |            |          |           |           |       |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **50**         | **7.640 ms** | **0.0179 ms** | **0.0159 ms** |  **1.13** |    **0.00** | **15.6250** | **267.51 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 50         | 6.764 ms | 0.0145 ms | 0.0128 ms |  1.00 |    0.00 | 15.6250 | 267.33 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 50         | 6.392 ms | 0.0243 ms | 0.0216 ms |  0.94 |    0.00 | 15.6250 | 267.33 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 50         | 7.698 ms | 1.8198 ms | 0.0998 ms |  1.14 |    0.01 | 15.6250 | 267.36 KB |        1.00 |
