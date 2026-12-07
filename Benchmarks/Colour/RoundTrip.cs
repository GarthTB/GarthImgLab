namespace Benchmarks.Colour;

using BenchmarkDotNet.Attributes;
using GarthImgLab.Colour;

public class RoundTrip {
    readonly Random _rand = new(42);
    [Params(16, 18, 20, 24)] public int N;

    Tri[] _points = null!; // 长度 2^N

    [GlobalSetup]
    public void Setup() =>
        _points = [
            ..Enumerable.Range(0, 1 << N)
                .Select(_ => new Tri(_rand.NextDouble(), _rand.NextDouble(), _rand.NextDouble()))
        ];

    [Benchmark(Baseline = true)]
    public f64 ViaXyz() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = SRgb.FromXyz(SRgb.ToXyz(rgb));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaHsv() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = Hsv.ToSrgb(Hsv.FromSrgb(rgb));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaHsl() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = Hsl.ToSrgb(Hsl.FromSrgb(rgb));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaCieLChab() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = SRgb.FromXyz(CieLChab.ToXyz(CieLChab.FromXyz(SRgb.ToXyz(rgb))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaCieLChuv() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = SRgb.FromXyz(CieLChuv.ToXyz(CieLChuv.FromXyz(SRgb.ToXyz(rgb))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaJzCzhz() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = SRgb.FromXyz(JzCzhz.ToXyz(JzCzhz.FromXyz(SRgb.ToXyz(rgb))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaOkLCh() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = SRgb.FromXyz(OkLCh.ToXyz(OkLCh.FromXyz(SRgb.ToXyz(rgb))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaOkLChP() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = SRgb.FromXyz(OkLChP.ToXyz(OkLChP.FromXyz(SRgb.ToXyz(rgb))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public f64 ViaSUcs() {
        var sum = 0d;
        foreach (var rgb in _points) {
            var (r, g, b) = SRgb.FromXyz(SUcs.ToXyz(SUcs.FromXyz(SRgb.ToXyz(rgb))));
            sum += r + g + b;
        }
        return sum;
    }
}
