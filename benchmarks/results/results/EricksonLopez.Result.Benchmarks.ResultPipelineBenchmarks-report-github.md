```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                       | Job       | Runtime   | Mean       | Median     | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |---------- |---------- |-----------:|-----------:|------:|-------:|----------:|------------:|
| Map_Success_Lambda           | .NET 10.0 | .NET 10.0 |  0.2409 ns |  0.2407 ns |  0.03 |      - |         - |        0.00 |
| Map_Failure_Lambda           | .NET 10.0 | .NET 10.0 |  0.4992 ns |  0.4983 ns |  0.06 |      - |         - |        0.00 |
| Tap_Success_Lambda           | .NET 10.0 | .NET 10.0 |  0.5962 ns |  0.5963 ns |  0.07 |      - |         - |        0.00 |
| Map_Failure_TState           | .NET 10.0 | .NET 10.0 |  0.7269 ns |  0.7283 ns |  0.08 |      - |         - |        0.00 |
| Ensure_Success_Fails         | .NET 10.0 | .NET 10.0 |  0.7511 ns |  0.7506 ns |  0.09 |      - |         - |        0.00 |
| Ensure_Success_Passes_Lambda | .NET 10.0 | .NET 10.0 |  0.7539 ns |  0.7539 ns |  0.09 |      - |         - |        0.00 |
| Ensure_Success_Passes_TState | .NET 10.0 | .NET 10.0 |  0.7624 ns |  0.7626 ns |  0.09 |      - |         - |        0.00 |
| Map_Success_TState           | .NET 10.0 | .NET 10.0 |  0.7678 ns |  0.7675 ns |  0.09 |      - |         - |        0.00 |
| Tap_Success_TState           | .NET 10.0 | .NET 10.0 |  1.4244 ns |  1.4247 ns |  0.16 |      - |         - |        0.00 |
| Tap_Success_TState           | .NET 9.0  | .NET 9.0  |  1.4364 ns |  1.4364 ns |  0.17 |      - |         - |        0.00 |
| Tap_Success_TState           | .NET 8.0  | .NET 8.0  |  1.4472 ns |  1.4473 ns |  0.17 |      - |         - |        0.00 |
| Bind_Failure_Lambda          | .NET 9.0  | .NET 9.0  |  2.7516 ns |  2.7495 ns |  0.32 |      - |         - |        0.00 |
| Bind_Failure_Lambda          | .NET 10.0 | .NET 10.0 |  3.2772 ns |  3.2766 ns |  0.38 |      - |         - |        0.00 |
| Bind_Success_TState          | .NET 9.0  | .NET 9.0  |  3.2992 ns |  3.1576 ns |  0.38 |      - |         - |        0.00 |
| Bind_Success_Lambda          | .NET 9.0  | .NET 9.0  |  3.3340 ns |  3.1869 ns |  0.38 |      - |         - |        0.00 |
| Bind_Failure_Lambda          | .NET 8.0  | .NET 8.0  |  3.7372 ns |  3.7374 ns |  0.43 |      - |         - |        0.00 |
| Bind_Success_TState          | .NET 8.0  | .NET 8.0  |  3.7908 ns |  3.7900 ns |  0.44 |      - |         - |        0.00 |
| Bind_Success_Lambda          | .NET 8.0  | .NET 8.0  |  4.1648 ns |  4.1665 ns |  0.48 |      - |         - |        0.00 |
| Bind_Success_Lambda          | .NET 10.0 | .NET 10.0 |  4.5227 ns |  4.5222 ns |  0.52 |      - |         - |        0.00 |
| Bind_Success_TState          | .NET 10.0 | .NET 10.0 |  4.6900 ns |  4.6889 ns |  0.54 |      - |         - |        0.00 |
| Ensure_Success_Fails         | .NET 8.0  | .NET 8.0  |  5.1503 ns |  5.1501 ns |  0.59 |      - |         - |        0.00 |
| Ensure_Success_Passes_TState | .NET 8.0  | .NET 8.0  |  5.1585 ns |  5.1595 ns |  0.59 |      - |         - |        0.00 |
| Ensure_Success_Fails         | .NET 9.0  | .NET 9.0  |  5.1592 ns |  5.1597 ns |  0.59 |      - |         - |        0.00 |
| Ensure_Success_Passes_TState | .NET 9.0  | .NET 9.0  |  5.1752 ns |  5.1762 ns |  0.60 |      - |         - |        0.00 |
| Ensure_Success_Passes_Lambda | .NET 8.0  | .NET 8.0  |  5.1808 ns |  5.1798 ns |  0.60 |      - |         - |        0.00 |
| Ensure_Success_Passes_Lambda | .NET 9.0  | .NET 9.0  |  5.1928 ns |  5.1917 ns |  0.60 |      - |         - |        0.00 |
| Map_Failure_TState           | .NET 9.0  | .NET 9.0  |  5.4062 ns |  5.4066 ns |  0.62 |      - |         - |        0.00 |
| Map_Success_TState           | .NET 9.0  | .NET 9.0  |  5.4207 ns |  5.4193 ns |  0.62 |      - |         - |        0.00 |
| Map_Success_TState           | .NET 8.0  | .NET 8.0  |  5.4310 ns |  5.4278 ns |  0.62 |      - |         - |        0.00 |
| Map_Failure_TState           | .NET 8.0  | .NET 8.0  |  5.5011 ns |  5.4876 ns |  0.63 |      - |         - |        0.00 |
| Tap_Success_Lambda           | .NET 8.0  | .NET 8.0  |  7.1742 ns |  7.1639 ns |  0.83 | 0.0038 |      64 B |        1.00 |
| Tap_Success_Lambda           | .NET 9.0  | .NET 9.0  |  8.5162 ns |  8.4965 ns |  0.98 | 0.0038 |      64 B |        1.00 |
| Map_Failure_Lambda           | .NET 8.0  | .NET 8.0  |  8.5825 ns |  8.5799 ns |  0.99 | 0.0038 |      64 B |        1.00 |
| Map_Failure_Lambda           | .NET 9.0  | .NET 9.0  |  8.6594 ns |  8.6305 ns |  1.00 | 0.0038 |      64 B |        1.00 |
| Map_Success_Lambda           | .NET 9.0  | .NET 9.0  |  8.6697 ns |  8.6629 ns |  1.00 | 0.0038 |      64 B |        1.00 |
| Map_Success_Lambda           | .NET 8.0  | .NET 8.0  |  8.6957 ns |  8.7090 ns |  1.00 | 0.0038 |      64 B |        1.00 |
| FullPipeline_Lambda          | .NET 10.0 | .NET 10.0 | 11.3834 ns | 11.3912 ns |  1.31 | 0.0019 |      32 B |        0.50 |
| FullPipeline_TState          | .NET 10.0 | .NET 10.0 | 11.6388 ns | 11.6314 ns |  1.34 | 0.0019 |      32 B |        0.50 |
| FullPipeline_TState          | .NET 9.0  | .NET 9.0  | 12.0047 ns | 11.9983 ns |  1.38 | 0.0019 |      32 B |        0.50 |
| FullPipeline_TState          | .NET 8.0  | .NET 8.0  | 12.6441 ns | 12.6811 ns |  1.45 | 0.0019 |      32 B |        0.50 |
| Match_Success_Lambda         | .NET 10.0 | .NET 10.0 | 23.7586 ns | 23.7503 ns |  2.73 | 0.0019 |      32 B |        0.50 |
| Match_Success_TState         | .NET 10.0 | .NET 10.0 | 24.4212 ns | 24.4324 ns |  2.81 | 0.0024 |      40 B |        0.62 |
| FullPipeline_Lambda          | .NET 8.0  | .NET 8.0  | 25.4218 ns | 25.4496 ns |  2.92 | 0.0095 |     160 B |        2.50 |
| Match_Success_Lambda         | .NET 9.0  | .NET 9.0  | 26.3189 ns | 26.3059 ns |  3.03 | 0.0019 |      32 B |        0.50 |
| Match_Success_TState         | .NET 9.0  | .NET 9.0  | 27.5425 ns | 27.5492 ns |  3.17 | 0.0024 |      40 B |        0.62 |
| FullPipeline_Lambda          | .NET 9.0  | .NET 9.0  | 27.7478 ns | 27.9489 ns |  3.19 | 0.0095 |     160 B |        2.50 |
| Match_Success_Lambda         | .NET 8.0  | .NET 8.0  | 44.7963 ns | 44.8241 ns |  5.15 | 0.0019 |      32 B |        0.50 |
| Match_Success_TState         | .NET 8.0  | .NET 8.0  | 56.6978 ns | 56.6975 ns |  6.52 | 0.0024 |      40 B |        0.62 |
