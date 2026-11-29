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
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **10**         | **1.458 ms** | **0.0090 ms** | **0.0080 ms** |  **1.11** |    **0.01** |  **1.9531** |  **51.83 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 10         | 1.310 ms | 0.0074 ms | 0.0066 ms |  1.00 |    0.01 |  1.9531 |  51.83 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 10         | 1.235 ms | 0.0023 ms | 0.0019 ms |  0.94 |    0.00 |  1.9531 |  51.83 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 10         | 1.468 ms | 0.1180 ms | 0.0065 ms |  1.12 |    0.01 |  1.9531 |  51.76 KB |        1.00 |
|                                           |           |           |                |             |             |            |          |           |           |       |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **25**         | **3.752 ms** | **0.0121 ms** | **0.0107 ms** |  **1.15** |    **0.01** |  **7.8125** | **131.03 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 25         | 3.254 ms | 0.0187 ms | 0.0166 ms |  1.00 |    0.01 |  7.8125 | 130.89 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 25         | 3.101 ms | 0.0096 ms | 0.0085 ms |  0.95 |    0.01 |  7.8125 | 130.89 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 25         | 3.744 ms | 0.6612 ms | 0.0362 ms |  1.15 |    0.01 |  7.8125 | 130.61 KB |        1.00 |
|                                           |           |           |                |             |             |            |          |           |           |       |         |         |           |             |
| **&#39;Expression.Compile Cold Start (N types)&#39;** | **.NET 10.0** | **.NET 10.0** | **Default**        | **Default**     | **Default**     | **50**         | **7.794 ms** | **0.0549 ms** | **0.0459 ms** |  **1.14** |    **0.01** | **15.6250** | **267.29 KB** |        **1.00** |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 8.0  | .NET 8.0  | Default        | Default     | Default     | 50         | 6.831 ms | 0.0618 ms | 0.0516 ms |  1.00 |    0.01 | 15.6250 | 267.61 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | .NET 9.0  | .NET 9.0  | Default        | Default     | Default     | 50         | 6.475 ms | 0.0270 ms | 0.0226 ms |  0.95 |    0.01 | 15.6250 | 266.98 KB |        1.00 |
| &#39;Expression.Compile Cold Start (N types)&#39; | ShortRun  | .NET 10.0 | 3              | 1           | 3           | 50         | 7.946 ms | 6.0270 ms | 0.3304 ms |  1.16 |    0.04 | 15.6250 | 266.53 KB |        1.00 |
