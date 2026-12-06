```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                      | Job       | Runtime   | Mean      | Ratio | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------- |---------- |----------:|------:|-------:|----------:|------------:|
| Map_SyncCompleted           | .NET 10.0 | .NET 10.0 |  15.22 ns |  0.92 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 10.0 | .NET 10.0 |  15.28 ns |  0.92 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 10.0 | .NET 10.0 |  15.63 ns |  0.94 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 10.0 | .NET 10.0 |  15.63 ns |  0.95 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted           | .NET 9.0  | .NET 9.0  |  15.96 ns |  0.96 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 9.0  | .NET 9.0  |  16.11 ns |  0.97 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 9.0  | .NET 9.0  |  16.25 ns |  0.98 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 9.0  | .NET 9.0  |  16.27 ns |  0.98 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 8.0  | .NET 8.0  |  16.35 ns |  0.99 | 0.0095 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 10.0 | .NET 10.0 |  16.42 ns |  0.99 | 0.0100 |     168 B |        1.05 |
| Ensure_SyncCompleted_Fails  | .NET 8.0  | .NET 8.0  |  16.46 ns |  1.00 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 8.0  | .NET 8.0  |  16.50 ns |  1.00 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted           | .NET 8.0  | .NET 8.0  |  16.54 ns |  1.00 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 8.0  | .NET 8.0  |  16.90 ns |  1.02 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 10.0 | .NET 10.0 |  17.27 ns |  1.04 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 9.0  | .NET 9.0  |  18.76 ns |  1.13 | 0.0095 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 8.0  | .NET 8.0  |  19.58 ns |  1.18 | 0.0100 |     168 B |        1.05 |
| Bind_SyncCompleted          | .NET 9.0  | .NET 9.0  |  20.36 ns |  1.23 | 0.0100 |     168 B |        1.05 |
| Tap_SyncCompleted           | .NET 10.0 | .NET 10.0 |  22.46 ns |  1.36 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 8.0  | .NET 8.0  |  24.61 ns |  1.49 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 9.0  | .NET 9.0  |  27.03 ns |  1.63 | 0.0148 |     248 B |        1.55 |
| Map_AsyncCompleted          | .NET 10.0 | .NET 10.0 | 734.31 ns | 44.39 | 0.0143 |     239 B |        1.49 |
| Failure_Map_AsyncCompleted  | .NET 10.0 | .NET 10.0 | 734.88 ns | 44.43 | 0.0143 |     240 B |        1.50 |
| Failure_Map_AsyncCompleted  | .NET 9.0  | .NET 9.0  | 742.82 ns | 44.91 | 0.0143 |     240 B |        1.50 |
| Map_AsyncCompleted          | .NET 9.0  | .NET 9.0  | 743.66 ns | 44.96 | 0.0143 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 8.0  | .NET 8.0  | 763.81 ns | 46.18 | 0.0143 |     240 B |        1.50 |
| Failure_Map_AsyncCompleted  | .NET 8.0  | .NET 8.0  | 765.79 ns | 46.30 | 0.0143 |     240 B |        1.50 |
