namespace Benchmarks.Colour;

using BenchmarkDotNet.Attributes;
using GarthImgLab.Colour;

public class RoundTrip {
    const int Samples = 65536; // 随机点数
    readonly Tri[] _points = [..GenPoints()];

    [Benchmark(Baseline = true)]
    public double ViaXyz() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = SRgb.FromXyz(SRgb.ToXyz(p));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaHsv() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = Hsv.ToSrgb(Hsv.FromSrgb(p));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaHsl() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = Hsl.ToSrgb(Hsl.FromSrgb(p));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaCieLChab() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = SRgb.FromXyz(CieLChab.ToXyz(CieLChab.FromXyz(SRgb.ToXyz(p))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaCieLChuv() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = SRgb.FromXyz(CieLChuv.ToXyz(CieLChuv.FromXyz(SRgb.ToXyz(p))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaJzCzhz() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = SRgb.FromXyz(JzCzhz.ToXyz(JzCzhz.FromXyz(SRgb.ToXyz(p))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaOkLCh() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = SRgb.FromXyz(OkLCh.ToXyz(OkLCh.FromXyz(SRgb.ToXyz(p))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaOkLChP() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = SRgb.FromXyz(OkLChP.ToXyz(OkLChP.FromXyz(SRgb.ToXyz(p))));
            sum += r + g + b;
        }
        return sum;
    }

    [Benchmark]
    public double ViaSUcs() {
        var sum = 0d;
        foreach (var p in _points) {
            var (r, g, b) = SRgb.FromXyz(SUcs.ToXyz(SUcs.FromXyz(SRgb.ToXyz(p))));
            sum += r + g + b;
        }
        return sum;
    }

    static IEnumerable<Tri> GenPoints() {
        Random rand = new(42);
        for (var i = 0; i < Samples; i++)
            yield return new(rand.NextDouble(), rand.NextDouble(), rand.NextDouble());
    }
}
