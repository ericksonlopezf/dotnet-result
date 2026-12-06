```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                   | Job       | Runtime   | Mean        | Median      | Ratio      | Allocated | Alloc Ratio |
|------------------------- |---------- |---------- |------------:|------------:|-----------:|----------:|------------:|
| Success_NonGeneric       | .NET 9.0  | .NET 9.0  |   0.0000 ns |   0.0000 ns |      0.000 |         - |          NA |
| Failure_NonGeneric       | .NET 9.0  | .NET 9.0  |   0.0000 ns |   0.0000 ns |      0.000 |         - |          NA |
| Success_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0004 ns |   0.0000 ns |      0.026 |         - |          NA |
| Success_String           | .NET 10.0 | .NET 10.0 |   0.0009 ns |   0.0005 ns |      0.053 |         - |          NA |
| Failure_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0009 ns |   0.0009 ns |      0.054 |         - |          NA |
| Failure_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0010 ns |   0.0008 ns |      0.062 |         - |          NA |
| Success_String           | .NET 8.0  | .NET 8.0  |   0.0164 ns |   0.0162 ns |      0.986 |         - |          NA |
| ImplicitConversion_Value | .NET 10.0 | .NET 10.0 |   0.0166 ns |   0.0166 ns |      0.999 |         - |          NA |
| Success_Int              | .NET 10.0 | .NET 10.0 |   0.0167 ns |   0.0166 ns |      1.002 |         - |          NA |
| Success_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0167 ns |   0.0170 ns |      1.004 |         - |          NA |
| Success_String           | .NET 9.0  | .NET 9.0  |   0.0192 ns |   0.0196 ns |      1.156 |         - |          NA |
| ImplicitConversion_Error | .NET 10.0 | .NET 10.0 |   0.2575 ns |   0.2577 ns |     15.473 |         - |          NA |
| Failure_Int              | .NET 10.0 | .NET 10.0 |   0.2581 ns |   0.2582 ns |     15.509 |         - |          NA |
| Success_Int              | .NET 8.0  | .NET 8.0  |   4.5683 ns |   4.5684 ns |    274.520 |         - |          NA |
| ImplicitConversion_Value | .NET 8.0  | .NET 8.0  |   4.5684 ns |   4.5684 ns |    274.524 |         - |          NA |
| ImplicitConversion_Error | .NET 8.0  | .NET 8.0  |   4.5690 ns |   4.5695 ns |    274.559 |         - |          NA |
| Success_Int              | .NET 9.0  | .NET 9.0  |   4.5691 ns |   4.5688 ns |    274.564 |         - |          NA |
| ImplicitConversion_Value | .NET 9.0  | .NET 9.0  |   4.5694 ns |   4.5695 ns |    274.582 |         - |          NA |
| Failure_Int              | .NET 8.0  | .NET 8.0  |   4.5703 ns |   4.5701 ns |    274.638 |         - |          NA |
| Failure_Int              | .NET 9.0  | .NET 9.0  |   4.5855 ns |   4.5856 ns |    275.550 |         - |          NA |
| ImplicitConversion_Error | .NET 9.0  | .NET 9.0  |   4.5870 ns |   4.5881 ns |    275.640 |         - |          NA |
| Success_Guid             | .NET 10.0 | .NET 10.0 | 711.9831 ns | 711.9689 ns | 42,784.317 |         - |          NA |
| Success_Guid             | .NET 9.0  | .NET 9.0  | 815.3769 ns | 815.3460 ns | 48,997.436 |         - |          NA |
| Success_Guid             | .NET 8.0  | .NET 8.0  | 819.4278 ns | 819.2680 ns | 49,240.858 |         - |          NA |
