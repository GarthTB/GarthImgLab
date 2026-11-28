using BenchmarkDotNet.Running;
using Benchmarks.Colour;
using Benchmarks.Models;

BenchmarkRunner.Run<MaxCLutCtor>();
BenchmarkRunner.Run<RoundTrip>();
BenchmarkRunner.Run<ImgApplyCoarse>();
