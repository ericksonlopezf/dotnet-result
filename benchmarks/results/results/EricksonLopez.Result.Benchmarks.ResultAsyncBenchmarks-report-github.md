```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                      | Job       | Runtime   | Mean      | Ratio | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------- |---------- |----------:|------:|-------:|----------:|------------:|
| Map_SyncCompleted           | .NET 10.0 | .NET 10.0 |  11.71 ns |  0.91 | 0.0096 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 10.0 | .NET 10.0 |  11.71 ns |  0.91 | 0.0096 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 10.0 | .NET 10.0 |  12.03 ns |  0.93 | 0.0096 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 10.0 | .NET 10.0 |  12.13 ns |  0.94 | 0.0096 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 9.0  | .NET 9.0  |  12.15 ns |  0.94 | 0.0096 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 10.0 | .NET 10.0 |  12.19 ns |  0.95 | 0.0100 |     168 B |        1.05 |
| Map_SyncCompleted           | .NET 9.0  | .NET 9.0  |  12.27 ns |  0.95 | 0.0096 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 9.0  | .NET 9.0  |  12.59 ns |  0.98 | 0.0096 |     160 B |        1.00 |
| Ensure_SyncCompleted_Fails  | .NET 8.0  | .NET 8.0  |  12.61 ns |  0.98 | 0.0096 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 9.0  | .NET 9.0  |  12.63 ns |  0.98 | 0.0096 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 8.0  | .NET 8.0  |  12.64 ns |  0.98 | 0.0096 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 10.0 | .NET 10.0 |  12.84 ns |  1.00 | 0.0096 |     160 B |        1.00 |
| Map_SyncCompleted_TState    | .NET 8.0  | .NET 8.0  |  12.86 ns |  1.00 | 0.0096 |     160 B |        1.00 |
| Map_SyncCompleted           | .NET 8.0  | .NET 8.0  |  12.90 ns |  1.00 | 0.0096 |     160 B |        1.00 |
| Ensure_SyncCompleted_Passes | .NET 9.0  | .NET 9.0  |  13.01 ns |  1.01 | 0.0096 |     160 B |        1.00 |
| Failure_Map_SyncCompleted   | .NET 8.0  | .NET 8.0  |  13.22 ns |  1.02 | 0.0096 |     160 B |        1.00 |
| Bind_SyncCompleted          | .NET 8.0  | .NET 8.0  |  13.60 ns |  1.05 | 0.0100 |     168 B |        1.05 |
| Bind_SyncCompleted          | .NET 9.0  | .NET 9.0  |  13.77 ns |  1.07 | 0.0100 |     168 B |        1.05 |
| Tap_SyncCompleted           | .NET 10.0 | .NET 10.0 |  16.41 ns |  1.27 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 8.0  | .NET 8.0  |  17.35 ns |  1.35 | 0.0148 |     248 B |        1.55 |
| Tap_SyncCompleted           | .NET 9.0  | .NET 9.0  |  17.71 ns |  1.37 | 0.0148 |     248 B |        1.55 |
| Failure_Map_AsyncCompleted  | .NET 10.0 | .NET 10.0 | 601.51 ns | 46.63 | 0.0134 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 8.0  | .NET 8.0  | 609.72 ns | 47.27 | 0.0134 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 10.0 | .NET 10.0 | 634.13 ns | 49.16 | 0.0134 |     239 B |        1.49 |
| Map_AsyncCompleted          | .NET 9.0  | .NET 9.0  | 644.74 ns | 49.99 | 0.0134 |     239 B |        1.49 |
| Failure_Map_AsyncCompleted  | .NET 8.0  | .NET 8.0  | 659.14 ns | 51.10 | 0.0134 |     239 B |        1.49 |
| Failure_Map_AsyncCompleted  | .NET 9.0  | .NET 9.0  | 659.22 ns | 51.11 | 0.0134 |     239 B |        1.49 |
