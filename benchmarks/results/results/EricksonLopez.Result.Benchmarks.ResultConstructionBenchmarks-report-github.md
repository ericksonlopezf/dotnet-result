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
| Failure_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0001 ns |   0.0000 ns |      0.005 |         - |          NA |
| Success_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0003 ns |   0.0000 ns |      0.016 |         - |          NA |
| Success_String           | .NET 10.0 | .NET 10.0 |   0.0009 ns |   0.0007 ns |      0.057 |         - |          NA |
| Failure_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0011 ns |   0.0004 ns |      0.068 |         - |          NA |
| Success_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0162 ns |   0.0158 ns |      1.003 |         - |          NA |
| Success_Int              | .NET 10.0 | .NET 10.0 |   0.0170 ns |   0.0172 ns |      1.051 |         - |          NA |
| ImplicitConversion_Value | .NET 10.0 | .NET 10.0 |   0.0177 ns |   0.0173 ns |      1.094 |         - |          NA |
| Success_String           | .NET 9.0  | .NET 9.0  |   0.0180 ns |   0.0174 ns |      1.113 |         - |          NA |
| Success_String           | .NET 8.0  | .NET 8.0  |   0.0181 ns |   0.0179 ns |      1.117 |         - |          NA |
| Failure_Int              | .NET 10.0 | .NET 10.0 |   0.2554 ns |   0.2561 ns |     15.772 |         - |          NA |
| ImplicitConversion_Error | .NET 10.0 | .NET 10.0 |   0.2563 ns |   0.2561 ns |     15.825 |         - |          NA |
| Success_Int              | .NET 9.0  | .NET 9.0  |   4.5681 ns |   4.5679 ns |    282.055 |         - |          NA |
| Failure_Int              | .NET 8.0  | .NET 8.0  |   4.5686 ns |   4.5685 ns |    282.083 |         - |          NA |
| Success_Int              | .NET 8.0  | .NET 8.0  |   4.5689 ns |   4.5683 ns |    282.103 |         - |          NA |
| ImplicitConversion_Error | .NET 8.0  | .NET 8.0  |   4.5690 ns |   4.5688 ns |    282.112 |         - |          NA |
| ImplicitConversion_Value | .NET 9.0  | .NET 9.0  |   4.5696 ns |   4.5700 ns |    282.150 |         - |          NA |
| ImplicitConversion_Value | .NET 8.0  | .NET 8.0  |   4.5696 ns |   4.5697 ns |    282.151 |         - |          NA |
| Failure_Int              | .NET 9.0  | .NET 9.0  |   4.5845 ns |   4.5840 ns |    283.067 |         - |          NA |
| ImplicitConversion_Error | .NET 9.0  | .NET 9.0  |   4.5858 ns |   4.5860 ns |    283.148 |         - |          NA |
| Success_Guid             | .NET 10.0 | .NET 10.0 | 713.5508 ns | 713.6890 ns | 44,057.877 |         - |          NA |
| Success_Guid             | .NET 9.0  | .NET 9.0  | 814.2575 ns | 814.2553 ns | 50,275.965 |         - |          NA |
| Success_Guid             | .NET 8.0  | .NET 8.0  | 823.9319 ns | 823.8519 ns | 50,873.306 |         - |          NA |
