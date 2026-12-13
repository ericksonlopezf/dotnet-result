```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.31GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                   | Job       | Runtime   | Mean        | Median      | Ratio      | Allocated | Alloc Ratio |
|------------------------- |---------- |---------- |------------:|------------:|-----------:|----------:|------------:|
| Success_NonGeneric       | .NET 9.0  | .NET 9.0  |   0.0000 ns |   0.0000 ns |      0.000 |         - |          NA |
| Failure_NonGeneric       | .NET 9.0  | .NET 9.0  |   0.0000 ns |   0.0000 ns |      0.000 |         - |          NA |
| Failure_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0006 ns |   0.0000 ns |      0.039 |         - |          NA |
| Success_String           | .NET 10.0 | .NET 10.0 |   0.0023 ns |   0.0000 ns |      0.141 |         - |          NA |
| Failure_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0037 ns |   0.0038 ns |      0.221 |         - |          NA |
| Success_NonGeneric       | .NET 8.0  | .NET 8.0  |   0.0167 ns |   0.0165 ns |      1.001 |         - |          NA |
| ImplicitConversion_Value | .NET 10.0 | .NET 10.0 |   0.0172 ns |   0.0175 ns |      1.029 |         - |          NA |
| Success_String           | .NET 9.0  | .NET 9.0  |   0.0181 ns |   0.0175 ns |      1.084 |         - |          NA |
| Success_String           | .NET 8.0  | .NET 8.0  |   0.0187 ns |   0.0191 ns |      1.123 |         - |          NA |
| Success_Int              | .NET 10.0 | .NET 10.0 |   0.0198 ns |   0.0178 ns |      1.186 |         - |          NA |
| Success_NonGeneric       | .NET 10.0 | .NET 10.0 |   0.0688 ns |   0.0651 ns |      4.129 |         - |          NA |
| Failure_Int              | .NET 10.0 | .NET 10.0 |   0.2542 ns |   0.2536 ns |     15.245 |         - |          NA |
| ImplicitConversion_Error | .NET 10.0 | .NET 10.0 |   0.2568 ns |   0.2567 ns |     15.401 |         - |          NA |
| Failure_Int              | .NET 8.0  | .NET 8.0  |   4.5688 ns |   4.5683 ns |    274.011 |         - |          NA |
| ImplicitConversion_Error | .NET 8.0  | .NET 8.0  |   4.5729 ns |   4.5722 ns |    274.257 |         - |          NA |
| ImplicitConversion_Value | .NET 9.0  | .NET 9.0  |   4.5744 ns |   4.5721 ns |    274.343 |         - |          NA |
| Success_Int              | .NET 9.0  | .NET 9.0  |   4.5767 ns |   4.5763 ns |    274.486 |         - |          NA |
| Failure_Int              | .NET 9.0  | .NET 9.0  |   4.5859 ns |   4.5859 ns |    275.033 |         - |          NA |
| ImplicitConversion_Error | .NET 9.0  | .NET 9.0  |   4.5898 ns |   4.5889 ns |    275.269 |         - |          NA |
| Success_Int              | .NET 8.0  | .NET 8.0  |   4.5903 ns |   4.5816 ns |    275.300 |         - |          NA |
| ImplicitConversion_Value | .NET 8.0  | .NET 8.0  |   4.5958 ns |   4.5864 ns |    275.628 |         - |          NA |
| Success_Guid             | .NET 10.0 | .NET 10.0 | 712.1211 ns | 712.2155 ns | 42,708.842 |         - |          NA |
| Success_Guid             | .NET 9.0  | .NET 9.0  | 814.5356 ns | 814.4541 ns | 48,851.066 |         - |          NA |
| Success_Guid             | .NET 8.0  | .NET 8.0  | 819.4740 ns | 819.4296 ns | 49,147.238 |         - |          NA |
