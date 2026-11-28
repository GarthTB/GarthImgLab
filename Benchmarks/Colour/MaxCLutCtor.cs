namespace Benchmarks.Colour;

using System.Collections.Concurrent;
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using GarthImgLab.Colour;

[MemoryDiagnoser]
public class MaxCLutCtor {
    readonly Tri _w = SRgb.ToXyz(new(1, 1, 1)),
        _r = SRgb.ToXyz(new(1, 0, 0)),
        _b = SRgb.ToXyz(new(0, 0, 1)),
        _m = SRgb.ToXyz(new(1, 0, 1));

    [Params(6, 7, 8, 9, 10)] public int Cost;

    [Params("CIELCh(ab)", "CIELCh(uv)", "JzCzhz", "OkLCh", "OkLCh+", "sUCS")]
    public string SpaceName = null!;

    double _maxL, _maxC;
    int _nl, _nh, _bisect;
    Func<Tri, Tri> _toXyz = null!;

    [GlobalSetup]
    public void Setup() {
        _nl = (1 << Cost) + 1;
        _nh = 1 << (Cost + 2);
        _bisect = 2 * Cost;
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
    public float[] Ser() {
        var lut = new float[_nl * _nh];
        var lStep = _maxL / (_nl - 1);
        for (var i = 1; i < _nl - 1; i++) { // 黑点与白点色度为 0
            var l = i * lStep;
            var row = i * _nh;
            for (var j = 0; j < _nh; j++) lut[row + j] = (float)SolveC(l, j * (360d / _nh));
        }
        return lut;
    }

    [Benchmark]
    public float[] ParElm() {
        var lut = new float[_nl * _nh];
        var lStep = _maxL / (_nl - 1);
        Parallel.For(
            1, // 黑点与白点色度为 0
            _nl - 1,
            i => {
                var l = i * lStep;
                var row = i * _nh;
                for (var j = 0; j < _nh; j++) lut[row + j] = (float)SolveC(l, j * (360d / _nh));
            });
        return lut;
    }

    [Benchmark]
    public float[] ParRng() {
        var lut = new float[_nl * _nh];
        var lStep = _maxL / (_nl - 1);
        Parallel.ForEach(
            Partitioner.Create(1, _nl - 1), // 黑点与白点色度为 0
            rng => {
                for (var (i, to) = rng; i < to; i++) {
                    var l = i * lStep;
                    var row = i * _nh;
                    for (var j = 0; j < _nh; j++) lut[row + j] = (float)SolveC(l, j * (360d / _nh));
                }
            });
        return lut;
    }

    double SolveC(double l, double h) {
        double lo = 0, hi = _maxC;
        for (var n = 0; n < _bisect; n++) {
            var c = .5 * (lo + hi);
            if (SRgb.Contains(_toXyz(new(l, c, h))))
                lo = c;
            else
                hi = c;
        }
        return lo; // 略低估
    }
}
