```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                          | Job       | Runtime   | Mean        | Ratio | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |---------- |---------- |------------:|------:|-------:|----------:|------------:|
| Serialize_Result_Success        | .NET 10.0 | .NET 10.0 |    97.69 ns |  0.36 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 9.0  | .NET 9.0  |   117.35 ns |  0.44 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 8.0  | .NET 8.0  |   130.31 ns |  0.48 | 0.0038 |      64 B |        0.42 |
| Serialize_ResultOfT_Success     | .NET 10.0 | .NET 10.0 |   158.51 ns |  0.59 | 0.0043 |      72 B |        0.47 |
| Serialize_Error_NoMetadata      | .NET 10.0 | .NET 10.0 |   197.05 ns |  0.73 | 0.0091 |     152 B |        1.00 |
| Serialize_ResultOfT_Success     | .NET 8.0  | .NET 8.0  |   197.68 ns |  0.73 | 0.0043 |      72 B |        0.47 |
| Serialize_ResultOfT_Success     | .NET 9.0  | .NET 9.0  |   197.92 ns |  0.73 | 0.0043 |      72 B |        0.47 |
| Serialize_Error_NoMetadata      | .NET 9.0  | .NET 9.0  |   250.71 ns |  0.93 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_NoMetadata      | .NET 8.0  | .NET 8.0  |   269.29 ns |  1.00 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_StringMetadata  | .NET 10.0 | .NET 10.0 |   435.41 ns |  1.62 | 0.0224 |     376 B |        2.47 |
| Serialize_Error_InnerErrors     | .NET 10.0 | .NET 10.0 |   506.67 ns |  1.88 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_StringMetadata  | .NET 9.0  | .NET 9.0  |   515.36 ns |  1.91 | 0.0219 |     376 B |        2.47 |
| Serialize_Error_StringMetadata  | .NET 8.0  | .NET 8.0  |   562.98 ns |  2.09 | 0.0219 |     376 B |        2.47 |
| Serialize_Error_MixedMetadata   | .NET 10.0 | .NET 10.0 |   581.13 ns |  2.16 | 0.0305 |     512 B |        3.37 |
| Serialize_ResultOfT_Failure     | .NET 10.0 | .NET 10.0 |   659.33 ns |  2.45 | 0.0334 |     560 B |        3.68 |
| Serialize_Result_Failure        | .NET 10.0 | .NET 10.0 |   662.23 ns |  2.46 | 0.0334 |     560 B |        3.68 |
| Serialize_Error_InnerErrors     | .NET 9.0  | .NET 9.0  |   663.36 ns |  2.46 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_InnerErrors     | .NET 8.0  | .NET 8.0  |   689.04 ns |  2.56 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_MixedMetadata   | .NET 9.0  | .NET 9.0  |   722.35 ns |  2.68 | 0.0305 |     512 B |        3.37 |
| Serialize_Error_MixedMetadata   | .NET 8.0  | .NET 8.0  |   777.23 ns |  2.89 | 0.0305 |     512 B |        3.37 |
| Serialize_Result_Failure        | .NET 9.0  | .NET 9.0  |   792.95 ns |  2.94 | 0.0334 |     560 B |        3.68 |
| Serialize_Result_Failure        | .NET 8.0  | .NET 8.0  |   828.13 ns |  3.08 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 9.0  | .NET 9.0  |   871.16 ns |  3.24 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 8.0  | .NET 8.0  |   906.38 ns |  3.37 | 0.0334 |     560 B |        3.68 |
| Deserialize_Error_MixedMetadata | .NET 10.0 | .NET 10.0 | 1,008.19 ns |  3.74 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 9.0  | .NET 9.0  | 1,344.10 ns |  4.99 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 8.0  | .NET 8.0  | 1,471.44 ns |  5.46 | 0.1087 |    1832 B |       12.05 |
| RoundTrip_Result                | .NET 10.0 | .NET 10.0 | 2,049.85 ns |  7.61 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 9.0  | .NET 9.0  | 2,510.29 ns |  9.32 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 8.0  | .NET 8.0  | 2,686.15 ns |  9.97 | 0.1488 |    2504 B |       16.47 |
