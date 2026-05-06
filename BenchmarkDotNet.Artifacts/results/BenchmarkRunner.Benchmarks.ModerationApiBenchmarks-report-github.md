```

BenchmarkDotNet v0.15.4, Windows 11 (10.0.26200.8246)
Intel Core Ultra 7 265KF 3.90GHz, 1 CPU, 20 logical and 20 physical cores
.NET SDK 10.0.201
  [Host]     : .NET 10.0.5 (10.0.5, 10.0.526.15411), X64 RyuJIT x86-64-v3
  Job-VOCCLO : .NET 10.0.5 (10.0.5, 10.0.526.15411), X64 RyuJIT x86-64-v3

IterationCount=1  LaunchCount=1  WarmupCount=0  

```
| Method                    | Model            | Mean          | Error | Rank | Allocated |
|-------------------------- |----------------- |--------------:|------:|-----:|----------:|
| AnalyzeOneRequestForModel | deepseek-r1:1.5b |            NA |    NA |    ? |        NA |
| AnalyzeOneRequestForModel | deepseek-r1:8b   |            NA |    NA |    ? |        NA |
| AnalyzeOneRequestForModel | qwen2.5:14b      |            NA |    NA |    ? |        NA |
| AnalyzeOneRequestForModel | qwen2.5:7b       |            NA |    NA |    ? |        NA |
| AnalyzeOneRequestForModel | mistral:7b       |      1.083 ms |    NA |    1 |  11.55 KB |
| AnalyzeOneRequestForModel | llama3.1:8b      |      1.093 ms |    NA |    2 |  11.59 KB |
| AnalyzeOneRequestForModel | gemma2:9b        |      1.287 ms |    NA |    3 |  11.67 KB |
| AnalyzeOneRequestForModel | deepseek-r1:14b  |    228.409 ms |    NA |    4 |  29.57 KB |
| AnalyzeOneRequestForModel | qwen2.5:1.5b     | 57,230.988 ms |    NA |    5 |  48.21 KB |

Benchmarks with issues:
  ModerationApiBenchmarks.AnalyzeOneRequestForModel: Job-VOCCLO(IterationCount=1, LaunchCount=1, WarmupCount=0) [Model=deepseek-r1:1.5b]
  ModerationApiBenchmarks.AnalyzeOneRequestForModel: Job-VOCCLO(IterationCount=1, LaunchCount=1, WarmupCount=0) [Model=deepseek-r1:8b]
  ModerationApiBenchmarks.AnalyzeOneRequestForModel: Job-VOCCLO(IterationCount=1, LaunchCount=1, WarmupCount=0) [Model=qwen2.5:14b]
  ModerationApiBenchmarks.AnalyzeOneRequestForModel: Job-VOCCLO(IterationCount=1, LaunchCount=1, WarmupCount=0) [Model=qwen2.5:7b]
