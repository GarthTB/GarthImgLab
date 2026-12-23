namespace Benchmarks.Colour;

using System.Collections.Concurrent;
using GarthImgLab.Colour;

[MemoryDiagnoser, ReturnValueValidator, ThreadingDiagnoser]
public class MaxCLutCtorMock {
    const int Nl = 513, Nh = 2048, Iters = 19;
    const f64 HStep = 360d / Nh;

    [Params("CIELCh(ab)", "CIELCh(uv)", "JzCzhz", "OkLCh", "OkLCh+", "sUCS")]
    public Str SpaceName;

    f64 _maxL, _maxC;
    TriFn _toXyz = null!;

    [GlobalSetup]
    public void Setup() {
        if (Space.Get(SpaceName) is not LChSpace space) throw new Never();
        _maxL = space.MaxL;
        _maxC = space.MaxC;
        _toXyz = space.ToXyz;
    }

    [Benchmark(Baseline = true)]
    public f32[] SerElm() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        for (var i = Nh; i < Nh * (Nl - 1); i++) { // 纯黑纯白色度为 0
            var (x, y) = Math.DivRem(i, Nh);
            lut[i] = (f32)Bisect(x * lStep, y * HStep, maxC, toXyz);
        }

        return lut;
    }

    [Benchmark]
    public f32[] ParElm() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        Parallel.For(Nh, Nh * (Nl - 1), SolveMaxC); // 纯黑纯白色度为 0

        return lut;

        void SolveMaxC(int i) {
            var (x, y) = Math.DivRem(i, Nh);
            lut[i] = (f32)Bisect(x * lStep, y * HStep, maxC, toXyz);
        }
    }

    [Benchmark]
    public f32[] ParElmRng() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        var chunks = Partitioner.Create(Nh, Nh * (Nl - 1)); // 纯黑纯白色度为 0
        Parallel.ForEach(chunks, SolveMaxC);

        return lut;

        void SolveMaxC(Tuple<int, int> rng) {
            for (var (i, end) = rng; i < end; i++) {
                var (x, y) = Math.DivRem(i, Nh);
                lut[i] = (f32)Bisect(x * lStep, y * HStep, maxC, toXyz);
            }
        }
    }

    [Benchmark]
    public f32[] SerRow() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        for (var x = 1; x < Nl - 1; x++) { // 纯黑纯白色度为 0
            var i = x * Nh;
            var l = x * lStep;
            for (var y = 0; y < Nh; y++) lut[i + y] = (f32)Bisect(l, y * HStep, maxC, toXyz);
        }

        return lut;
    }

    [Benchmark]
    public f32[] ParRow() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        Parallel.For(1, Nl - 1, SolveMaxC); // 纯黑纯白色度为 0

        return lut;

        void SolveMaxC(int x) {
            var i = x * Nh;
            var l = x * lStep;
            for (var y = 0; y < Nh; y++) lut[i + y] = (f32)Bisect(l, y * HStep, maxC, toXyz);
        }
    }

    [Benchmark]
    public f32[] ParRowRng() {
        var maxC = _maxC; // 缓存
        var toXyz = _toXyz;
        var lStep = _maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        var chunks = Partitioner.Create(1, Nl - 1); // 纯黑纯白色度为 0
        Parallel.ForEach(chunks, SolveMaxC);

        return lut;

        void SolveMaxC(Tuple<int, int> rng) {
            for (var (x, end) = rng; x < end; x++) {
                var i = x * Nh;
                var l = x * lStep;
                for (var y = 0; y < Nh; y++) lut[i + y] = (f32)Bisect(l, y * HStep, maxC, toXyz);
            }
        }
    }

    static f64 Bisect(f64 l, f64 h, f64 maxC, TriFn toXyz) {
        f64 lo = 0, hi = maxC;
        for (var i = 0; i < Iters; i++) {
            var c = .5 * (lo + hi);
            if (LinSRgb.Contains(toXyz(new(l, c, h))))
                lo = c;
            else
                hi = c;
        }
        return .5 * (lo + hi);
    }
}
