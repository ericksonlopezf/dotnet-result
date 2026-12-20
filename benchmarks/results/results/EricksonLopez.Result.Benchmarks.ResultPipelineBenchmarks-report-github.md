```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4


```
| Method                       | Job       | Runtime   | Mean       | Median     | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |---------- |---------- |-----------:|-----------:|------:|-------:|----------:|------------:|
| Map_Success_Lambda           | .NET 10.0 | .NET 10.0 |  0.0148 ns |  0.0106 ns | 0.002 |      - |         - |        0.00 |
| Tap_Success_Lambda           | .NET 10.0 | .NET 10.0 |  0.0482 ns |  0.0473 ns | 0.008 |      - |         - |        0.00 |
| Map_Failure_Lambda           | .NET 10.0 | .NET 10.0 |  0.0564 ns |  0.0620 ns | 0.009 |      - |         - |        0.00 |
| Map_Failure_TState           | .NET 10.0 | .NET 10.0 |  0.2328 ns |  0.2320 ns | 0.037 |      - |         - |        0.00 |
| Ensure_Success_Passes_Lambda | .NET 10.0 | .NET 10.0 |  0.2930 ns |  0.2862 ns | 0.047 |      - |         - |        0.00 |
| Map_Success_TState           | .NET 10.0 | .NET 10.0 |  0.2979 ns |  0.2970 ns | 0.048 |      - |         - |        0.00 |
| Ensure_Success_Passes_TState | .NET 10.0 | .NET 10.0 |  0.4200 ns |  0.4195 ns | 0.067 |      - |         - |        0.00 |
| Ensure_Success_Fails         | .NET 10.0 | .NET 10.0 |  0.4581 ns |  0.4616 ns | 0.073 |      - |         - |        0.00 |
| Tap_Success_TState           | .NET 8.0  | .NET 8.0  |  0.5769 ns |  0.5742 ns | 0.092 |      - |         - |        0.00 |
| Tap_Success_TState           | .NET 9.0  | .NET 9.0  |  0.6085 ns |  0.6110 ns | 0.097 |      - |         - |        0.00 |
| Tap_Success_TState           | .NET 10.0 | .NET 10.0 |  0.6371 ns |  0.6439 ns | 0.102 |      - |         - |        0.00 |
| Bind_Failure_Lambda          | .NET 9.0  | .NET 9.0  |  1.8957 ns |  1.9006 ns | 0.302 |      - |         - |        0.00 |
| Bind_Failure_Lambda          | .NET 8.0  | .NET 8.0  |  1.9700 ns |  1.9711 ns | 0.314 |      - |         - |        0.00 |
| Bind_Failure_Lambda          | .NET 10.0 | .NET 10.0 |  2.1837 ns |  2.1799 ns | 0.348 |      - |         - |        0.00 |
| Bind_Success_Lambda          | .NET 8.0  | .NET 8.0  |  2.3275 ns |  2.3250 ns | 0.371 |      - |         - |        0.00 |
| Bind_Success_Lambda          | .NET 9.0  | .NET 9.0  |  2.3558 ns |  2.3670 ns | 0.376 |      - |         - |        0.00 |
| Bind_Success_TState          | .NET 9.0  | .NET 9.0  |  2.3661 ns |  2.3794 ns | 0.377 |      - |         - |        0.00 |
| Bind_Success_TState          | .NET 8.0  | .NET 8.0  |  2.3775 ns |  2.3807 ns | 0.379 |      - |         - |        0.00 |
| Bind_Success_TState          | .NET 10.0 | .NET 10.0 |  2.6727 ns |  2.6741 ns | 0.426 |      - |         - |        0.00 |
| Bind_Success_Lambda          | .NET 10.0 | .NET 10.0 |  2.6798 ns |  2.6791 ns | 0.427 |      - |         - |        0.00 |
| Map_Failure_TState           | .NET 9.0  | .NET 9.0  |  3.6491 ns |  3.6424 ns | 0.582 |      - |         - |        0.00 |
| Map_Failure_TState           | .NET 8.0  | .NET 8.0  |  3.6717 ns |  3.6691 ns | 0.585 |      - |         - |        0.00 |
| Map_Success_TState           | .NET 8.0  | .NET 8.0  |  3.7937 ns |  3.7902 ns | 0.605 |      - |         - |        0.00 |
| Ensure_Success_Passes_TState | .NET 8.0  | .NET 8.0  |  3.8236 ns |  3.8097 ns | 0.610 |      - |         - |        0.00 |
| Map_Success_TState           | .NET 9.0  | .NET 9.0  |  3.8491 ns |  3.8461 ns | 0.614 |      - |         - |        0.00 |
| Ensure_Success_Passes_Lambda | .NET 8.0  | .NET 8.0  |  3.8866 ns |  3.8699 ns | 0.620 |      - |         - |        0.00 |
| Ensure_Success_Fails         | .NET 8.0  | .NET 8.0  |  3.9147 ns |  3.9154 ns | 0.624 |      - |         - |        0.00 |
| Ensure_Success_Passes_Lambda | .NET 9.0  | .NET 9.0  |  3.9459 ns |  3.9575 ns | 0.629 |      - |         - |        0.00 |
| Ensure_Success_Passes_TState | .NET 9.0  | .NET 9.0  |  3.9932 ns |  3.9950 ns | 0.637 |      - |         - |        0.00 |
| Ensure_Success_Fails         | .NET 9.0  | .NET 9.0  |  4.0257 ns |  4.0283 ns | 0.642 |      - |         - |        0.00 |
| Tap_Success_Lambda           | .NET 8.0  | .NET 8.0  |  4.4069 ns |  4.4019 ns | 0.703 | 0.0038 |      64 B |        1.00 |
| Tap_Success_Lambda           | .NET 9.0  | .NET 9.0  |  4.5044 ns |  4.4888 ns | 0.718 | 0.0038 |      64 B |        1.00 |
| Map_Failure_Lambda           | .NET 8.0  | .NET 8.0  |  6.2032 ns |  6.1600 ns | 0.989 | 0.0038 |      64 B |        1.00 |
| Map_Success_Lambda           | .NET 8.0  | .NET 8.0  |  6.2718 ns |  6.2632 ns | 1.000 | 0.0038 |      64 B |        1.00 |
| Map_Success_Lambda           | .NET 9.0  | .NET 9.0  |  6.3460 ns |  6.2636 ns | 1.012 | 0.0038 |      64 B |        1.00 |
| Map_Failure_Lambda           | .NET 9.0  | .NET 9.0  |  6.6014 ns |  6.5857 ns | 1.053 | 0.0038 |      64 B |        1.00 |
| FullPipeline_Lambda          | .NET 10.0 | .NET 10.0 |  7.3036 ns |  7.3405 ns | 1.165 | 0.0019 |      32 B |        0.50 |
| FullPipeline_TState          | .NET 8.0  | .NET 8.0  |  8.3367 ns |  8.3505 ns | 1.329 | 0.0019 |      32 B |        0.50 |
| FullPipeline_TState          | .NET 9.0  | .NET 9.0  |  8.4686 ns |  8.4751 ns | 1.350 | 0.0019 |      32 B |        0.50 |
| FullPipeline_TState          | .NET 10.0 | .NET 10.0 |  8.4739 ns |  8.4289 ns | 1.351 | 0.0019 |      32 B |        0.50 |
| Match_Success_Lambda         | .NET 10.0 | .NET 10.0 | 12.9647 ns | 12.9246 ns | 2.067 | 0.0019 |      32 B |        0.50 |
| Match_Success_TState         | .NET 10.0 | .NET 10.0 | 14.0611 ns | 14.0382 ns | 2.242 | 0.0024 |      40 B |        0.62 |
| FullPipeline_Lambda          | .NET 8.0  | .NET 8.0  | 15.4445 ns | 15.4326 ns | 2.463 | 0.0095 |     160 B |        2.50 |
| FullPipeline_Lambda          | .NET 9.0  | .NET 9.0  | 17.2927 ns | 17.3437 ns | 2.757 | 0.0095 |     160 B |        2.50 |
| Match_Success_Lambda         | .NET 9.0  | .NET 9.0  | 17.2981 ns | 17.3063 ns | 2.758 | 0.0019 |      32 B |        0.50 |
| Match_Success_TState         | .NET 9.0  | .NET 9.0  | 17.9766 ns | 17.9461 ns | 2.866 | 0.0024 |      40 B |        0.62 |
| Match_Success_Lambda         | .NET 8.0  | .NET 8.0  | 26.5373 ns | 26.5534 ns | 4.231 | 0.0019 |      32 B |        0.50 |
| Match_Success_TState         | .NET 8.0  | .NET 8.0  | 27.2733 ns | 27.2673 ns | 4.349 | 0.0024 |      40 B |        0.62 |
