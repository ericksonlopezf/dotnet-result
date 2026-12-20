```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.405
  [Host]    : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 9.0  : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v4
  .NET 10.0 : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v4
  .NET 8.0  : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v4


```
| Method               | Job       | Runtime   | Count | Mean       | Median     | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------- |---------- |---------- |------ |-----------:|-----------:|------:|-------:|----------:|------------:|
| Combine_AllSuccess   | .NET 9.0  | .NET 9.0  | 4     |   2.890 ns |   2.887 ns |  0.82 |      - |         - |          NA |
| Combine_AllSuccess   | .NET 10.0 | .NET 10.0 | 4     |   3.424 ns |   3.423 ns |  0.97 |      - |         - |          NA |
| Combine_AllSuccess   | .NET 8.0  | .NET 8.0  | 4     |   3.537 ns |   3.555 ns |  1.00 |      - |         - |          NA |
| Combine_OneFailure   | .NET 9.0  | .NET 9.0  | 4     |   3.559 ns |   3.555 ns |  1.01 |      - |         - |          NA |
| Combine_OneFailure   | .NET 8.0  | .NET 8.0  | 4     |   3.743 ns |   3.731 ns |  1.06 |      - |         - |          NA |
| Combine_OneFailure   | .NET 10.0 | .NET 10.0 | 4     |   4.068 ns |   4.074 ns |  1.15 |      - |         - |          NA |
| Combine_HalfFailures | .NET 10.0 | .NET 10.0 | 4     |  62.196 ns |  62.215 ns | 17.59 | 0.0143 |     240 B |          NA |
| Combine_AllFailures  | .NET 10.0 | .NET 10.0 | 4     |  64.678 ns |  64.572 ns | 18.29 | 0.0162 |     272 B |          NA |
| Combine_HalfFailures | .NET 9.0  | .NET 9.0  | 4     |  73.379 ns |  73.279 ns | 20.75 | 0.0143 |     240 B |          NA |
| Combine_AllFailures  | .NET 9.0  | .NET 9.0  | 4     |  78.332 ns |  78.355 ns | 22.15 | 0.0162 |     272 B |          NA |
| Combine_HalfFailures | .NET 8.0  | .NET 8.0  | 4     | 111.814 ns | 111.717 ns | 31.62 | 0.0143 |     240 B |          NA |
| Combine_AllFailures  | .NET 8.0  | .NET 8.0  | 4     | 119.909 ns | 119.954 ns | 33.91 | 0.0162 |     272 B |          NA |
|                      |           |           |       |            |            |       |        |           |             |
| Combine_AllSuccess   | .NET 9.0  | .NET 9.0  | 16    |   7.479 ns |   7.486 ns |  0.90 |      - |         - |          NA |
| Combine_OneFailure   | .NET 9.0  | .NET 9.0  | 16    |   7.504 ns |   7.492 ns |  0.90 |      - |         - |          NA |
| Combine_AllSuccess   | .NET 8.0  | .NET 8.0  | 16    |   8.299 ns |   8.278 ns |  1.00 |      - |         - |          NA |
| Combine_OneFailure   | .NET 8.0  | .NET 8.0  | 16    |   8.735 ns |   8.768 ns |  1.05 |      - |         - |          NA |
| Combine_AllSuccess   | .NET 10.0 | .NET 10.0 | 16    |   9.664 ns |   9.650 ns |  1.16 |      - |         - |          NA |
| Combine_OneFailure   | .NET 10.0 | .NET 10.0 | 16    |  10.040 ns |  10.030 ns |  1.21 |      - |         - |          NA |
| Combine_HalfFailures | .NET 10.0 | .NET 10.0 | 16    |  75.800 ns |  75.741 ns |  9.14 | 0.0200 |     336 B |          NA |
| Combine_HalfFailures | .NET 9.0  | .NET 9.0  | 16    |  96.645 ns |  96.877 ns | 11.65 | 0.0200 |     336 B |          NA |
| Combine_AllFailures  | .NET 10.0 | .NET 10.0 | 16    | 103.420 ns | 102.687 ns | 12.47 | 0.0281 |     472 B |          NA |
| Combine_AllFailures  | .NET 9.0  | .NET 9.0  | 16    | 118.471 ns | 118.528 ns | 14.28 | 0.0281 |     472 B |          NA |
| Combine_HalfFailures | .NET 8.0  | .NET 8.0  | 16    | 133.191 ns | 132.816 ns | 16.05 | 0.0200 |     336 B |          NA |
| Combine_AllFailures  | .NET 8.0  | .NET 8.0  | 16    | 153.675 ns | 153.631 ns | 18.52 | 0.0281 |     472 B |          NA |
|                      |           |           |       |            |            |       |        |           |             |
| Combine_AllSuccess   | .NET 9.0  | .NET 9.0  | 64    |  21.952 ns |  21.983 ns |  0.85 |      - |         - |          NA |
| Combine_OneFailure   | .NET 9.0  | .NET 9.0  | 64    |  22.231 ns |  22.284 ns |  0.86 |      - |         - |          NA |
| Combine_AllSuccess   | .NET 8.0  | .NET 8.0  | 64    |  25.803 ns |  25.853 ns |  1.00 |      - |         - |          NA |
| Combine_OneFailure   | .NET 8.0  | .NET 8.0  | 64    |  26.555 ns |  26.574 ns |  1.03 |      - |         - |          NA |
| Combine_AllSuccess   | .NET 10.0 | .NET 10.0 | 64    |  34.860 ns |  34.893 ns |  1.35 |      - |         - |          NA |
| Combine_OneFailure   | .NET 10.0 | .NET 10.0 | 64    |  35.450 ns |  34.916 ns |  1.37 |      - |         - |          NA |
| Combine_HalfFailures | .NET 10.0 | .NET 10.0 | 64    | 181.826 ns | 182.197 ns |  7.05 | 0.0434 |     728 B |          NA |
| Combine_HalfFailures | .NET 9.0  | .NET 9.0  | 64    | 190.456 ns | 189.945 ns |  7.38 | 0.0434 |     728 B |          NA |
| Combine_HalfFailures | .NET 8.0  | .NET 8.0  | 64    | 219.423 ns | 218.936 ns |  8.51 | 0.0434 |     728 B |          NA |
| Combine_AllFailures  | .NET 9.0  | .NET 9.0  | 64    | 269.313 ns | 270.285 ns | 10.44 | 0.0739 |    1240 B |          NA |
| Combine_AllFailures  | .NET 10.0 | .NET 10.0 | 64    | 269.548 ns | 266.873 ns | 10.45 | 0.0739 |    1240 B |          NA |
| Combine_AllFailures  | .NET 8.0  | .NET 8.0  | 64    | 292.818 ns | 293.354 ns | 11.35 | 0.0739 |    1240 B |          NA |
