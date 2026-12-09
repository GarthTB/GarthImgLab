namespace Benchmarks.Colour;

using System.Collections.Concurrent;
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using GarthImgLab.Colour;

[MemoryDiagnoser, ThreadingDiagnoser]
public class MaxCLutCtorCost {
    readonly Tri _w = SRgb.ToXyz(new(1, 1, 1)),
        _r = SRgb.ToXyz(new(1, 0, 0)),
        _b = SRgb.ToXyz(new(0, 0, 1)),
        _m = SRgb.ToXyz(new(1, 0, 1));

    [Params(5, 6, 7, 8, 9, 10, 11, 12)] public int Lvl;
    [Params(0, 1, 2, 3, 4, 5)] public int SpaceId;

    f64 _maxL, _maxC;
    int _nl, _nh, _iters;
    Func<Tri, Tri> _toXyz = null!;

    [GlobalSetup]
    public void Setup() {
        _nl = (1 << Lvl) + 1;
        _nh = 1 << (Lvl + 2);
        _iters = 2 * Lvl + 1;
        (_maxL, _maxC, _toXyz) = SpaceId switch {
            0 => (CieLChab.FromXyz(_w).C1, CieLChab.FromXyz(_b).C2, (Func<Tri, Tri>)CieLChab.ToXyz),
            1 => (CieLChuv.FromXyz(_w).C1, CieLChuv.FromXyz(_r).C2, CieLChuv.ToXyz),
            2 => (JzCzhz.FromXyz(_w).C1, JzCzhz.FromXyz(_b).C2, JzCzhz.ToXyz),
            3 => (OkLCh.FromXyz(_w).C1, OkLCh.FromXyz(_m).C2, OkLCh.ToXyz),
            4 => (OkLChP.FromXyz(_w).C1, OkLChP.FromXyz(_m).C2, OkLChP.ToXyz),
            5 => (SUcs.FromXyz(_w).C1, SUcs.FromXyz(_r).C2, SUcs.ToXyz),
            _ => throw new UnreachableException()
        };
    }

    [Benchmark]
    public f32[] Ctor() {
        int nl = _nl, nh = _nh, iters = _iters; // 缓存
        var maxC = _maxC;
        var toXyz = _toXyz;

        var lStep = _maxL / (nl - 1);
        var hStep = 360d / nh;

        var lut = new f32[nl * nh];
        var chunks = Partitioner.Create(nh, (nl - 1) * nh); // 纯黑纯白色度为 0
        Parallel.ForEach(chunks, SolveMaxC);
        return lut;

        void SolveMaxC(Tuple<int, int> rng) {
            for (var (i, end) = rng; i < end; i++) {
                var (x, y) = Math.DivRem(i, nh);
                lut[i] = (f32)Bisect(x * lStep, y * hStep, maxC, toXyz, iters);
            }
        }
    }

    static f64 Bisect(f64 l, f64 h, f64 maxC, Func<Tri, Tri> toXyz, f64 iters) {
        f64 lo = 0, hi = maxC;
        for (var i = 0; i < iters; i++) {
            var c = .5 * (lo + hi);
            if (LinSRgb.Contains(toXyz(new(l, c, h))))
                lo = c;
            else
                hi = c;
        }
        return .5 * (lo + hi);
    }
}
