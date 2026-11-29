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
| Map_SyncCompleted           | .NET 10.0 | .NET 10.0 |  15.48 ns |  0.88 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 10.0 | .NET 10.0 |  15.75 ns |  0.90 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 10.0 | .NET 10.0 |  15.91 ns |  0.91 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 10.0 | .NET 10.0 |  16.00 ns |  0.91 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 9.0  | .NET 9.0  |  16.37 ns |  0.93 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 8.0  | .NET 8.0  |  16.42 ns |  0.94 | 0.0095 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 10.0 | .NET 10.0 |  16.63 ns |  0.95 | 0.0100 |     168 B |        1.05 |
| Failure_Map_SyncCompleted   | .NET 10.0 | .NET 10.0 |  16.66 ns |  0.95 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 9.0  | .NET 9.0  |  16.69 ns |  0.95 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 8.0  | .NET 8.0  |  16.73 ns |  0.96 | 0.0095 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 9.0  | .NET 9.0  |  16.85 ns |  0.96 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 8.0  | .NET 8.0  |  17.37 ns |  0.99 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted           | .NET 8.0  | .NET 8.0  |  17.52 ns |  1.00 | 0.0095 |     160 B |        1.00 |
| Map_SyncCompleted           | .NET 9.0  | .NET 9.0  |  17.75 ns |  1.01 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 9.0  | .NET 9.0  |  18.14 ns |  1.04 | 0.0095 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 8.0  | .NET 8.0  |  18.66 ns |  1.07 | 0.0095 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 8.0  | .NET 8.0  |  20.05 ns |  1.14 | 0.0100 |     168 B |        1.05 |
| Bind_SyncCompleted          | .NET 9.0  | .NET 9.0  |  20.50 ns |  1.17 | 0.0100 |     168 B |        1.05 |
| Tap_SyncCompleted           | .NET 10.0 | .NET 10.0 |  22.80 ns |  1.30 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 8.0  | .NET 8.0  |  25.27 ns |  1.44 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 9.0  | .NET 9.0  |  31.38 ns |  1.79 | 0.0148 |     248 B |        1.55 |
| Map_AsyncCompleted          | .NET 8.0  | .NET 8.0  | 700.55 ns | 39.99 | 0.0143 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 10.0 | .NET 10.0 | 723.27 ns | 41.29 | 0.0143 |     239 B |        1.49 |
| Failure_Map_AsyncCompleted  | .NET 8.0  | .NET 8.0  | 724.11 ns | 41.34 | 0.0143 |     240 B |        1.50 |
| Failure_Map_AsyncCompleted  | .NET 9.0  | .NET 9.0  | 727.73 ns | 41.55 | 0.0143 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 9.0  | .NET 9.0  | 727.91 ns | 41.56 | 0.0143 |     239 B |        1.49 |
| Failure_Map_AsyncCompleted  | .NET 10.0 | .NET 10.0 | 730.96 ns | 41.73 | 0.0143 |     239 B |        1.49 |
