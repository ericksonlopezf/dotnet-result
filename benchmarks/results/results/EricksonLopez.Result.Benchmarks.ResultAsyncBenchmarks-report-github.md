```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.31GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                      | Job       | Runtime   | Mean      | Ratio | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------- |---------- |----------:|------:|-------:|----------:|------------:|
| Map_SyncCompleted           | .NET 9.0  | .NET 9.0  |  16.61 ns |  0.93 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 9.0  | .NET 9.0  |  16.66 ns |  0.93 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 10.0 | .NET 10.0 |  16.77 ns |  0.94 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 10.0 | .NET 10.0 |  17.00 ns |  0.95 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 9.0  | .NET 9.0  |  17.31 ns |  0.97 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 9.0  | .NET 9.0  |  17.61 ns |  0.98 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 10.0 | .NET 10.0 |  17.73 ns |  0.99 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted           | .NET 10.0 | .NET 10.0 |  17.80 ns |  0.99 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted           | .NET 8.0  | .NET 8.0  |  17.91 ns |  1.00 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 9.0  | .NET 9.0  |  18.00 ns |  1.01 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 10.0 | .NET 10.0 |  18.23 ns |  1.02 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 8.0  | .NET 8.0  |  18.53 ns |  1.04 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 8.0  | .NET 8.0  |  18.59 ns |  1.04 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 8.0  | .NET 8.0  |  18.60 ns |  1.04 | 0.0095 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 10.0 | .NET 10.0 |  18.72 ns |  1.05 | 0.0100 |     168 B |        1.05 |
| Map_SyncCompleted_TState    | .NET 8.0  | .NET 8.0  |  18.77 ns |  1.05 | 0.0095 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 9.0  | .NET 9.0  |  20.27 ns |  1.13 | 0.0100 |     168 B |        1.05 |
| Bind_SyncCompleted          | .NET 8.0  | .NET 8.0  |  22.15 ns |  1.24 | 0.0100 |     168 B |        1.05 |
| Tap_SyncCompleted           | .NET 10.0 | .NET 10.0 |  24.49 ns |  1.37 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 8.0  | .NET 8.0  |  27.44 ns |  1.53 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 9.0  | .NET 9.0  |  29.41 ns |  1.64 | 0.0148 |     248 B |        1.55 |
| Map_AsyncCompleted          | .NET 10.0 | .NET 10.0 | 747.61 ns | 41.75 | 0.0134 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 9.0  | .NET 9.0  | 762.44 ns | 42.58 | 0.0143 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 8.0  | .NET 8.0  | 763.84 ns | 42.66 | 0.0143 |     240 B |        1.50 |
| Failure_Map_AsyncCompleted  | .NET 9.0  | .NET 9.0  | 774.73 ns | 43.27 | 0.0143 |     239 B |        1.49 |
| Failure_Map_AsyncCompleted  | .NET 8.0  | .NET 8.0  | 779.27 ns | 43.52 | 0.0143 |     240 B |        1.50 |
| Failure_Map_AsyncCompleted  | .NET 10.0 | .NET 10.0 | 784.61 ns | 43.82 | 0.0143 |     239 B |        1.49 |
