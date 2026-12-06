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
| Serialize_Result_Success        | .NET 10.0 | .NET 10.0 |    99.17 ns |  0.37 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 9.0  | .NET 9.0  |   114.46 ns |  0.42 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 8.0  | .NET 8.0  |   119.82 ns |  0.44 | 0.0038 |      64 B |        0.42 |
| Serialize_ResultOfT_Success     | .NET 10.0 | .NET 10.0 |   151.56 ns |  0.56 | 0.0043 |      72 B |        0.47 |
| Serialize_ResultOfT_Success     | .NET 9.0  | .NET 9.0  |   197.64 ns |  0.73 | 0.0043 |      72 B |        0.47 |
| Serialize_ResultOfT_Success     | .NET 8.0  | .NET 8.0  |   204.80 ns |  0.75 | 0.0043 |      72 B |        0.47 |
| Serialize_Error_NoMetadata      | .NET 10.0 | .NET 10.0 |   207.32 ns |  0.76 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_NoMetadata      | .NET 9.0  | .NET 9.0  |   252.93 ns |  0.93 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_NoMetadata      | .NET 8.0  | .NET 8.0  |   271.36 ns |  1.00 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_StringMetadata  | .NET 10.0 | .NET 10.0 |   424.83 ns |  1.57 | 0.0224 |     376 B |        2.47 |
| Serialize_Error_InnerErrors     | .NET 10.0 | .NET 10.0 |   511.74 ns |  1.89 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_StringMetadata  | .NET 9.0  | .NET 9.0  |   530.01 ns |  1.95 | 0.0219 |     376 B |        2.47 |
| Serialize_Error_StringMetadata  | .NET 8.0  | .NET 8.0  |   561.08 ns |  2.07 | 0.0219 |     376 B |        2.47 |
| Serialize_Error_MixedMetadata   | .NET 10.0 | .NET 10.0 |   579.16 ns |  2.13 | 0.0305 |     512 B |        3.37 |
| Serialize_Result_Failure        | .NET 10.0 | .NET 10.0 |   654.56 ns |  2.41 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 10.0 | .NET 10.0 |   661.72 ns |  2.44 | 0.0334 |     560 B |        3.68 |
| Serialize_Error_InnerErrors     | .NET 8.0  | .NET 8.0  |   699.76 ns |  2.58 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_InnerErrors     | .NET 9.0  | .NET 9.0  |   701.15 ns |  2.58 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_MixedMetadata   | .NET 9.0  | .NET 9.0  |   719.63 ns |  2.65 | 0.0305 |     512 B |        3.37 |
| Serialize_Error_MixedMetadata   | .NET 8.0  | .NET 8.0  |   765.81 ns |  2.82 | 0.0305 |     512 B |        3.37 |
| Serialize_Result_Failure        | .NET 9.0  | .NET 9.0  |   824.89 ns |  3.04 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 9.0  | .NET 9.0  |   834.59 ns |  3.08 | 0.0334 |     560 B |        3.68 |
| Serialize_Result_Failure        | .NET 8.0  | .NET 8.0  |   839.16 ns |  3.09 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 8.0  | .NET 8.0  |   875.91 ns |  3.23 | 0.0334 |     560 B |        3.68 |
| Deserialize_Error_MixedMetadata | .NET 10.0 | .NET 10.0 |   974.09 ns |  3.59 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 9.0  | .NET 9.0  | 1,321.32 ns |  4.87 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 8.0  | .NET 8.0  | 1,453.23 ns |  5.36 | 0.1087 |    1832 B |       12.05 |
| RoundTrip_Result                | .NET 10.0 | .NET 10.0 | 2,031.59 ns |  7.49 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 9.0  | .NET 9.0  | 2,480.40 ns |  9.14 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 8.0  | .NET 8.0  | 2,674.01 ns |  9.85 | 0.1488 |    2504 B |       16.47 |
