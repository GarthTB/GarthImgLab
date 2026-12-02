using BenchmarkDotNet.Running;
using Benchmarks.Colour;
using Benchmarks.Models;

BenchmarkRunner.Run<MaxCLutCtorPar>();
BenchmarkRunner.Run<ImgApplyPar>();
