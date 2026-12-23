namespace Benchmarks.Colour;

using System.Collections.Concurrent;
using GarthImgLab.Colour;

[MemoryDiagnoser, ThreadingDiagnoser]
public class MaxCLutCtorCost {
    [Params(5, 6, 7, 8, 9, 10, 11, 12)] public int Lvl;

    [Params("CIELCh(ab)", "CIELCh(uv)", "JzCzhz", "OkLCh", "OkLCh+", "sUCS")]
    public Str SpaceName;

    f64 _maxL, _maxC;
    int _nl, _nh, _iters;
    TriFn _toXyz = null!;

    [GlobalSetup]
    public void Setup() {
        _nl = (1 << Lvl) + 1;
        _nh = 1 << (Lvl + 2);
        _iters = 2 * Lvl + 1;
        if (Space.Get(SpaceName) is not LChSpace space) throw new Never();
        _maxL = space.MaxL;
        _maxC = space.MaxC;
        _toXyz = space.ToXyz;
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

    static f64 Bisect(f64 l, f64 h, f64 maxC, TriFn toXyz, f64 iters) {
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
