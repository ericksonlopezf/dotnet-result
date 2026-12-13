```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.31GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method                          | Job       | Runtime   | Mean        | Ratio | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |---------- |---------- |------------:|------:|-------:|----------:|------------:|
| Serialize_Result_Success        | .NET 10.0 | .NET 10.0 |    98.45 ns |  0.37 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 9.0  | .NET 9.0  |   115.00 ns |  0.43 | 0.0038 |      64 B |        0.42 |
| Serialize_Result_Success        | .NET 8.0  | .NET 8.0  |   121.86 ns |  0.45 | 0.0038 |      64 B |        0.42 |
| Serialize_ResultOfT_Success     | .NET 10.0 | .NET 10.0 |   155.00 ns |  0.58 | 0.0043 |      72 B |        0.47 |
| Serialize_ResultOfT_Success     | .NET 8.0  | .NET 8.0  |   198.79 ns |  0.74 | 0.0043 |      72 B |        0.47 |
| Serialize_ResultOfT_Success     | .NET 9.0  | .NET 9.0  |   203.08 ns |  0.76 | 0.0043 |      72 B |        0.47 |
| Serialize_Error_NoMetadata      | .NET 10.0 | .NET 10.0 |   203.57 ns |  0.76 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_NoMetadata      | .NET 9.0  | .NET 9.0  |   254.47 ns |  0.95 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_NoMetadata      | .NET 8.0  | .NET 8.0  |   268.38 ns |  1.00 | 0.0091 |     152 B |        1.00 |
| Serialize_Error_StringMetadata  | .NET 10.0 | .NET 10.0 |   432.05 ns |  1.61 | 0.0224 |     376 B |        2.47 |
| Serialize_Error_InnerErrors     | .NET 10.0 | .NET 10.0 |   510.36 ns |  1.90 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_StringMetadata  | .NET 9.0  | .NET 9.0  |   524.74 ns |  1.96 | 0.0219 |     376 B |        2.47 |
| Serialize_Error_StringMetadata  | .NET 8.0  | .NET 8.0  |   568.55 ns |  2.12 | 0.0219 |     376 B |        2.47 |
| Serialize_Error_MixedMetadata   | .NET 10.0 | .NET 10.0 |   615.68 ns |  2.29 | 0.0305 |     512 B |        3.37 |
| Serialize_ResultOfT_Failure     | .NET 10.0 | .NET 10.0 |   665.06 ns |  2.48 | 0.0334 |     560 B |        3.68 |
| Serialize_Error_InnerErrors     | .NET 9.0  | .NET 9.0  |   678.16 ns |  2.53 | 0.0238 |     408 B |        2.68 |
| Serialize_Error_InnerErrors     | .NET 8.0  | .NET 8.0  |   692.67 ns |  2.58 | 0.0238 |     408 B |        2.68 |
| Serialize_Result_Failure        | .NET 10.0 | .NET 10.0 |   724.43 ns |  2.70 | 0.0334 |     560 B |        3.68 |
| Serialize_Error_MixedMetadata   | .NET 9.0  | .NET 9.0  |   724.69 ns |  2.70 | 0.0305 |     512 B |        3.37 |
| Serialize_Error_MixedMetadata   | .NET 8.0  | .NET 8.0  |   773.05 ns |  2.88 | 0.0305 |     512 B |        3.37 |
| Serialize_Result_Failure        | .NET 9.0  | .NET 9.0  |   804.05 ns |  3.00 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 9.0  | .NET 9.0  |   833.58 ns |  3.11 | 0.0334 |     560 B |        3.68 |
| Serialize_ResultOfT_Failure     | .NET 8.0  | .NET 8.0  |   849.82 ns |  3.17 | 0.0334 |     560 B |        3.68 |
| Serialize_Result_Failure        | .NET 8.0  | .NET 8.0  |   863.81 ns |  3.22 | 0.0334 |     560 B |        3.68 |
| Deserialize_Error_MixedMetadata | .NET 10.0 | .NET 10.0 | 1,067.13 ns |  3.98 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 9.0  | .NET 9.0  | 1,390.73 ns |  5.18 | 0.1087 |    1832 B |       12.05 |
| Deserialize_Error_MixedMetadata | .NET 8.0  | .NET 8.0  | 1,480.64 ns |  5.52 | 0.1087 |    1832 B |       12.05 |
| RoundTrip_Result                | .NET 10.0 | .NET 10.0 | 1,997.87 ns |  7.44 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 9.0  | .NET 9.0  | 2,555.23 ns |  9.52 | 0.1488 |    2504 B |       16.47 |
| RoundTrip_Result                | .NET 8.0  | .NET 8.0  | 2,679.19 ns |  9.98 | 0.1488 |    2504 B |       16.47 |
