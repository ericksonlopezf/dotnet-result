```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                          | Job       | Runtime   | Mean        | Ratio | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |---------- |---------- |------------:|------:|-------:|----------:|------------:|
| Serialize_Result_Success        | .NET 10.0 | .NET 10.0 |    62.47 ns |  0.36 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 9.0  | .NET 9.0  |    72.36 ns |  0.41 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 8.0  | .NET 8.0  |    80.92 ns |  0.46 | 0.0038 |      64 B |        0.42 |
| Serialize_ResultOfT_Success     | .NET 10.0 | .NET 10.0 |    96.71 ns |  0.55 | 0.0043 |      72 B |        0.47 |
| Serialize_Error_NoMetadata      | .NET 10.0 | .NET 10.0 |   129.26 ns |  0.74 | 0.0091 |     152 B |        1.00 |
| Serialize_ResultOfT_Success     | .NET 9.0  | .NET 9.0  |   130.25 ns |  0.74 | 0.0043 |      72 B |        0.47 |
| Serialize_ResultOfT_Success     | .NET 8.0  | .NET 8.0  |   133.87 ns |  0.76 | 0.0043 |      72 B |        0.47 |
| Serialize_Error_NoMetadata      | .NET 9.0  | .NET 9.0  |   169.59 ns |  0.97 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_NoMetadata      | .NET 8.0  | .NET 8.0  |   175.70 ns |  1.00 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_StringMetadata  | .NET 10.0 | .NET 10.0 |   303.63 ns |  1.73 | 0.0224 |     376 B |        2.47 |
| Serialize_Error_InnerErrors     | .NET 10.0 | .NET 10.0 |   334.70 ns |  1.91 | 0.0243 |     408 B |        2.68 |
| Serialize_Error_StringMetadata  | .NET 9.0  | .NET 9.0  |   356.63 ns |  2.03 | 0.0224 |     376 B |        2.47 |
| Serialize_Error_StringMetadata  | .NET 8.0  | .NET 8.0  |   376.36 ns |  2.14 | 0.0224 |     376 B |        2.47 |
| Serialize_Error_InnerErrors     | .NET 8.0  | .NET 8.0  |   447.60 ns |  2.55 | 0.0243 |     408 B |        2.68 |
| Serialize_Error_MixedMetadata   | .NET 10.0 | .NET 10.0 |   452.71 ns |  2.58 | 0.0305 |     512 B |        3.37 |
| Serialize_Error_InnerErrors     | .NET 9.0  | .NET 9.0  |   460.05 ns |  2.62 | 0.0243 |     408 B |        2.68 |
| Serialize_ResultOfT_Failure     | .NET 10.0 | .NET 10.0 |   491.66 ns |  2.80 | 0.0334 |     560 B |        3.68 |
| Serialize_Result_Failure        | .NET 10.0 | .NET 10.0 |   493.08 ns |  2.81 | 0.0334 |     560 B |        3.68 |
| Serialize_Error_MixedMetadata   | .NET 9.0  | .NET 9.0  |   521.21 ns |  2.97 | 0.0305 |     512 B |        3.37 |
| Serialize_Error_MixedMetadata   | .NET 8.0  | .NET 8.0  |   533.80 ns |  3.04 | 0.0305 |     512 B |        3.37 |
| Serialize_Result_Failure        | .NET 9.0  | .NET 9.0  |   592.51 ns |  3.37 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 9.0  | .NET 9.0  |   607.08 ns |  3.46 | 0.0334 |     560 B |        3.68 |
| Serialize_Result_Failure        | .NET 8.0  | .NET 8.0  |   632.20 ns |  3.60 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 8.0  | .NET 8.0  |   654.10 ns |  3.72 | 0.0334 |     560 B |        3.68 |
| Deserialize_Error_MixedMetadata | .NET 10.0 | .NET 10.0 |   791.11 ns |  4.50 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 9.0  | .NET 9.0  |   995.86 ns |  5.67 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 8.0  | .NET 8.0  | 1,072.96 ns |  6.11 | 0.1087 |    1832 B |       12.05 |
| RoundTrip_Result                | .NET 10.0 | .NET 10.0 | 1,540.31 ns |  8.77 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 9.0  | .NET 9.0  | 1,904.72 ns | 10.84 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 8.0  | .NET 8.0  | 2,063.86 ns | 11.75 | 0.1488 |    2504 B |       16.47 |
