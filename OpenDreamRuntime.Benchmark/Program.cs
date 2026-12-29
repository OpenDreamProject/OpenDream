using BenchmarkDotNet.Running;
using OpenDreamRuntime.Benchmark;

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
RuntimeBench.StopWorld();
