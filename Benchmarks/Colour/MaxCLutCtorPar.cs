namespace Benchmarks.Colour;

using System.Collections.Concurrent;
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using GarthImgLab.Colour;

[MemoryDiagnoser, ReturnValueValidator, ThreadingDiagnoser]
public class MaxCLutCtorPar {
    const int Nl = 257, Nh = 1024, Iters = 16;
    const double HStep = 360d / Nh;

    readonly Tri _w = SRgb.ToXyz(new(1, 1, 1)),
        _r = SRgb.ToXyz(new(1, 0, 0)),
        _b = SRgb.ToXyz(new(0, 0, 1)),
        _m = SRgb.ToXyz(new(1, 0, 1));

    [Params("CIELCh(ab)", "CIELCh(uv)", "JzCzhz", "OkLCh", "OkLCh+", "sUCS")]
    public string SpaceName = null!;

    double _maxL, _maxC;
    Func<Tri, Tri> _toXyz = null!;

    [GlobalSetup]
    public void Setup() =>
        (_maxL, _maxC, _toXyz) = SpaceName switch {
            "CIELCh(ab)" =>
                (CieLChab.FromXyz(_w).C1, CieLChab.FromXyz(_b).C2, (Func<Tri, Tri>)CieLChab.ToXyz),
            "CIELCh(uv)" => (CieLChuv.FromXyz(_w).C1, CieLChuv.FromXyz(_r).C2, CieLChuv.ToXyz),
            "JzCzhz" => (JzCzhz.FromXyz(_w).C1, JzCzhz.FromXyz(_b).C2, JzCzhz.ToXyz),
            "OkLCh" => (OkLCh.FromXyz(_w).C1, OkLCh.FromXyz(_m).C2, OkLCh.ToXyz),
            "OkLCh+" => (OkLChP.FromXyz(_w).C1, OkLChP.FromXyz(_m).C2, OkLChP.ToXyz),
            "sUCS" => (SUcs.FromXyz(_w).C1, SUcs.FromXyz(_r).C2, SUcs.ToXyz),
            _ => throw new UnreachableException()
        };

    [Benchmark(Baseline = true)]
    public float[] SerElm() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new float[Nl * Nh];

        for (var i = Nh; i < Nh * (Nl - 1); i++) { // 纯黑纯白色度为 0
            var (x, y) = Math.DivRem(i, Nh);
            lut[i] = Bisect(x * lStep, y * HStep, maxC, toXyz);
        }

        return lut;
    }

    [Benchmark]
    public float[] ParElm() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new float[Nl * Nh];

        Parallel.For(
            Nh, // 纯黑纯白色度为 0
            Nh * (Nl - 1),
            i => {
                var (x, y) = Math.DivRem(i, Nh);
                lut[i] = Bisect(x * lStep, y * HStep, maxC, toXyz);
            });

        return lut;
    }

    [Benchmark]
    public float[] ParElmRng() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new float[Nl * Nh];

        Parallel.ForEach(
            Partitioner.Create(Nh, Nh * (Nl - 1)), // 纯黑纯白色度为 0
            rng => {
                for (var (i, end) = rng; i < end; i++) {
                    var (x, y) = Math.DivRem(i, Nh);
                    lut[i] = Bisect(x * lStep, y * HStep, maxC, toXyz);
                }
            });

        return lut;
    }

    [Benchmark]
    public float[] SerRow() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new float[Nl * Nh];

        for (var x = 1; x < Nl - 1; x++) { // 纯黑纯白色度为 0
            var row = x * Nh;
            var l = x * lStep;
            for (var y = 0; y < Nh; y++) lut[row + y] = Bisect(l, y * HStep, maxC, toXyz);
        }

        return lut;
    }

    [Benchmark]
    public float[] ParRow() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new float[Nl * Nh];

        Parallel.For(
            1, // 纯黑纯白色度为 0
            Nl - 1,
            x => {
                var row = x * Nh;
                var l = x * lStep;
                for (var y = 0; y < Nh; y++) lut[row + y] = Bisect(l, y * HStep, maxC, toXyz);
            });

        return lut;
    }

    [Benchmark]
    public float[] ParRowRng() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new float[Nl * Nh];

        Parallel.ForEach(
            Partitioner.Create(1, Nl - 1), // 纯黑纯白色度为 0
            rng => {
                for (var (x, end) = rng; x < end; x++) {
                    var row = x * Nh;
                    var l = x * lStep;
                    for (var y = 0; y < Nh; y++) lut[row + y] = Bisect(l, y * HStep, maxC, toXyz);
                }
            });

        return lut;
    }

    static float Bisect(double l, double h, double maxC, Func<Tri, Tri> toXyz) {
        double lo = 0, hi = maxC;
        for (var i = 0; i < Iters; i++) {
            var c = .5 * (lo + hi);
            if (SRgb.Contains(toXyz(new(l, c, h))))
                lo = c;
            else
                hi = c;
        }
        return (float)lo; // 略低估
    }
}
