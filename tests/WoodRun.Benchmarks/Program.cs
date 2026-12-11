using BenchmarkDotNet.Running;
using WoodRun.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(RouterBenchmarks).Assembly).Run(args);
