namespace Benchmarks.Colour;

using System.Collections.Concurrent;
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using GarthImgLab.Colour;

[MemoryDiagnoser, ReturnValueValidator, ThreadingDiagnoser]
public class MaxCLutCtorCost {
    readonly Tri _w = SRgb.ToXyz(new(1, 1, 1)),
        _r = SRgb.ToXyz(new(1, 0, 0)),
        _b = SRgb.ToXyz(new(0, 0, 1)),
        _m = SRgb.ToXyz(new(1, 0, 1));

    [Params(6, 7, 8, 9, 10)] public int Cost;

    [Params("CIELCh(ab)", "CIELCh(uv)", "JzCzhz", "OkLCh", "OkLCh+", "sUCS")]
    public string SpaceName = null!;

    double _maxL, _maxC;
    int _nl, _nh, _iters;
    Func<Tri, Tri> _toXyz = null!;

    [GlobalSetup]
    public void Setup() {
        _nl = (1 << Cost) + 1;
        _nh = 1 << (Cost + 2);
        _iters = 2 * Cost;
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
    }

    [Benchmark(Baseline = true)]
    public float[] SerElm() {
        int nl = _nl, nh = _nh, iters = _iters; // 缓存
        var maxC = _maxC;
        var toXyz = _toXyz;

        var lut = new float[nl * nh];
        var lStep = _maxL / (nl - 1);
        var hStep = 360d / nh;
        for (var (idx, end) = (nh, nh * (nl - 1)); idx < end; idx++) { // 纯黑纯白色度为 0
            var (i, j) = Math.DivRem(idx, nh);
            lut[idx] = Bisect(i * lStep, j * hStep, maxC, iters, toXyz);
        }

        return lut;
    }

    [Benchmark]
    public float[] SerRow() {
        int nl = _nl, nh = _nh, iters = _iters; // 缓存
        var maxC = _maxC;
        var toXyz = _toXyz;

        var lut = new float[nl * nh];
        var lStep = _maxL / (nl - 1);
        var hStep = 360d / nh;
        for (var i = 1; i < nl - 1; i++) { // 纯黑纯白色度为 0
            var l = i * lStep;
            var row = i * nh;
            for (var j = 0; j < nh; j++) lut[row + j] = Bisect(l, j * hStep, maxC, iters, toXyz);
        }

        return lut;
    }

    [Benchmark]
    public float[] ParElm() {
        int nl = _nl, nh = _nh, iters = _iters; // 缓存
        var maxC = _maxC;
        var toXyz = _toXyz;

        var lut = new float[nl * nh];
        var lStep = _maxL / (nl - 1);
        var hStep = 360d / nh;
        Parallel.For(
            nh, // 纯黑纯白色度为 0
            nh * (nl - 1),
            idx => {
                var (i, j) = Math.DivRem(idx, nh);
                lut[idx] = Bisect(i * lStep, j * hStep, maxC, iters, toXyz);
            });

        return lut;
    }

    [Benchmark]
    public float[] ParRow() {
        int nl = _nl, nh = _nh, iters = _iters; // 缓存
        var maxC = _maxC;
        var toXyz = _toXyz;

        var lut = new float[nl * nh];
        var lStep = _maxL / (nl - 1);
        var hStep = 360d / nh;
        Parallel.For(
            1, // 纯黑纯白色度为 0
            nl - 1,
            i => {
                var l = i * lStep;
                var row = i * nh;
                for (var j = 0; j < nh; j++)
                    lut[row + j] = Bisect(l, j * hStep, maxC, iters, toXyz);
            });

        return lut;
    }

    [Benchmark]
    public float[] ParElmRng() {
        int nl = _nl, nh = _nh, iters = _iters; // 缓存
        var maxC = _maxC;
        var toXyz = _toXyz;

        var lut = new float[nl * nh];
        var lStep = _maxL / (nl - 1);
        var hStep = 360d / nh;
        Parallel.ForEach(
            Partitioner.Create(nh, nh * (nl - 1)), // 纯黑纯白色度为 0
            rng => {
                for (var (idx, end) = rng; idx < end; idx++) {
                    var (i, j) = Math.DivRem(idx, nh);
                    lut[idx] = Bisect(i * lStep, j * hStep, maxC, iters, toXyz);
                }
            });

        return lut;
    }

    [Benchmark]
    public float[] ParRowRng() {
        int nl = _nl, nh = _nh, iters = _iters; // 缓存
        var maxC = _maxC;
        var toXyz = _toXyz;

        var lut = new float[nl * nh];
        var lStep = _maxL / (nl - 1);
        var hStep = 360d / nh;
        Parallel.ForEach(
            Partitioner.Create(1, nl - 1), // 纯黑纯白色度为 0
            rng => {
                for (var (i, end) = rng; i < end; i++) {
                    var l = i * lStep;
                    var row = i * nh;
                    for (var j = 0; j < nh; j++)
                        lut[row + j] = Bisect(l, j * hStep, maxC, iters, toXyz);
                }
            });

        return lut;
    }

    static float Bisect(double l, double h, double maxC, int iters, Func<Tri, Tri> toXyz) {
        double lo = 0, hi = maxC;
        for (var i = 0; i < iters; i++) {
            var c = .5 * (lo + hi);
            if (SRgb.Contains(toXyz(new(l, c, h))))
                lo = c;
            else
                hi = c;
        }
        return (float)lo; // 略低估
    }
}
