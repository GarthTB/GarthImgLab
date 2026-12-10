namespace Tests.Colour;

using GarthImgLab.Colour;
using Xunit;
using Peak = (f64 LutC, f64 RefC, f64 Diff, f64 L, f64 H);

public static class MaxCLutNode {
    const f64 Th = 1e-3, Peak = .1, Ratio = .05; // 色度容差

    static readonly Tri W = SRgb.ToXyz(new(1, 1, 1)),
        R = SRgb.ToXyz(new(1, 0, 0)),
        B = SRgb.ToXyz(new(0, 0, 1)),
        M = SRgb.ToXyz(new(1, 0, 1));

    static readonly f64[] Ls = [..Enumerable.Range(0, 513).Select(static v => (f64)v / 512)];
    static readonly f64[] Hs = [..Enumerable.Range(0, 2048).Select(static v => 360d * v / 2048)];

    [Fact]
    public static void OfCieLChab() =>
        Check(CieLChab.MaxCLut.Value, CieLChab.FromXyz, CieLChab.ToXyz, B);

    [Fact]
    public static void OfCieLChuv() =>
        Check(CieLChuv.MaxCLut.Value, CieLChuv.FromXyz, CieLChuv.ToXyz, R);

    [Fact]
    public static void OfJzCzhz() => Check(JzCzhz.MaxCLut.Value, JzCzhz.FromXyz, JzCzhz.ToXyz, B);

    [Fact]
    public static void OfOkLCh() => Check(OkLCh.MaxCLut.Value, OkLCh.FromXyz, OkLCh.ToXyz, M);

    [Fact]
    public static void OfOkLChP() => Check(OkLChP.MaxCLut.Value, OkLChP.FromXyz, OkLChP.ToXyz, M);

    [Fact] public static void OfSUcs() => Check(SUcs.MaxCLut.Value, SUcs.FromXyz, SUcs.ToXyz, R);

    static void Check(MaxCLut lut, Func<Tri, Tri> fromXyz, Func<Tri, Tri> toXyz, Tri maxCXyz) {
        var maxL = fromXyz(W).C1;
        var maxC = fromXyz(maxCXyz).C2;
        var th = Th * maxC;

        var sum = Ls.Length * Hs.Length;
        int loCnt = 0, hiCnt = 0;
        Peak loPeak = new(), hiPeak = new();
        Lock gate = new();

        Parallel.For(
            0,
            sum,
            static () => (LoCnt: 0, HiCnt: 0, LoPeak: new Peak(), HiPeak: new Peak()),
            (i, _, local) => {
                var l = Ls[i / Hs.Length] * maxL;
                var h = Hs[i % Hs.Length];
                var lutC = lut[l, h];
                var refC = RefMaxC.Solve(l, h, maxL, maxC, toXyz);

                var diff = lutC - refC;
                if (diff < -th) local.LoCnt++;
                if (diff > th) local.HiCnt++;
                if (diff < local.LoPeak.Diff) local.LoPeak = (lutC, refC, diff, l, h);
                if (diff > local.HiPeak.Diff) local.HiPeak = (lutC, refC, diff, l, h);
                return local;
            },
            local => {
                lock (gate) {
                    loCnt += local.LoCnt;
                    hiCnt += local.HiCnt;
                    if (local.LoPeak.Diff < loPeak.Diff) loPeak = local.LoPeak;
                    if (local.HiPeak.Diff > hiPeak.Diff) hiPeak = local.HiPeak;
                }
            });

        (f64 Peak, f64 Ratio) lo = (loPeak.Diff / maxC, (f64)loCnt / sum);
        (f64 Peak, f64 Ratio) hi = (hiPeak.Diff / maxC, (f64)hiCnt / sum);
        Assert.True(lo.Peak >= -Peak && hi.Peak <= Peak && lo.Ratio + hi.Ratio <= Ratio, GenMsg());

        string GenMsg() =>
            $"输入点数  {sum}\n\n"
          + $"色度容差  {Th:G4}\n"
          + $"低估点数  {loCnt,-6}  ({lo.Ratio:P})\n"
          + $"高估点数  {hiCnt,-6}  ({hi.Ratio:P})\n\n"
          + $"最大低估  {lo.Peak:G4}\n"
          + $"LutC = {loPeak.LutC}\n"
          + $"RefC = {loPeak.RefC}\n"
          + $"L = {loPeak.L}\n"
          + $"H = {loPeak.H}\n\n"
          + $"最大高估  {hi.Peak:G4}\n"
          + $"LutC = {hiPeak.LutC}\n"
          + $"RefC = {hiPeak.RefC}\n"
          + $"L = {hiPeak.L}\n"
          + $"H = {hiPeak.H}\n";
    }
}

public static class MaxCLutLerp {
    const f64 Th = 1e-3, Peak = .1, Ratio = .05; // 色度容差
    static readonly Random Rand = new(42);

    static readonly Tri W = SRgb.ToXyz(new(1, 1, 1)),
        R = SRgb.ToXyz(new(1, 0, 0)),
        B = SRgb.ToXyz(new(0, 0, 1)),
        M = SRgb.ToXyz(new(1, 0, 1));

    static readonly Tri[] Points = [
        ..TestData.GenRgbPoints(),
        ..Enumerable.Range(0, 262144)
            .Select(static _ => new Tri(Rand.NextDouble(), Rand.NextDouble(), Rand.NextDouble()))
    ];

    [Fact]
    public static void OfCieLChab() =>
        Check(CieLChab.MaxCLut.Value, CieLChab.FromXyz, CieLChab.ToXyz, B);

    [Fact]
    public static void OfCieLChuv() =>
        Check(CieLChuv.MaxCLut.Value, CieLChuv.FromXyz, CieLChuv.ToXyz, R);

    [Fact]
    public static void OfJzCzhz() => Check(JzCzhz.MaxCLut.Value, JzCzhz.FromXyz, JzCzhz.ToXyz, B);

    [Fact]
    public static void OfOkLCh() => Check(OkLCh.MaxCLut.Value, OkLCh.FromXyz, OkLCh.ToXyz, M);

    [Fact]
    public static void OfOkLChP() => Check(OkLChP.MaxCLut.Value, OkLChP.FromXyz, OkLChP.ToXyz, M);

    [Fact] public static void OfSUcs() => Check(SUcs.MaxCLut.Value, SUcs.FromXyz, SUcs.ToXyz, R);

    static void Check(MaxCLut lut, Func<Tri, Tri> fromXyz, Func<Tri, Tri> toXyz, Tri maxCXyz) {
        var maxL = fromXyz(W).C1;
        var maxC = fromXyz(maxCXyz).C2;
        var th = Th * maxC;

        var sum = Points.Length;
        int loCnt = 0, hiCnt = 0;
        Peak loPeak = new(), hiPeak = new();
        Lock gate = new();

        Parallel.For(
            0,
            sum,
            static () => (LoCnt: 0, HiCnt: 0, LoPeak: new Peak(), HiPeak: new Peak()),
            (i, _, local) => {
                var (l, _, h) = fromXyz(SRgb.ToXyz(Points[i]));
                var lutC = lut[l, h];
                var refC = RefMaxC.Solve(l, h, maxL, maxC, toXyz);

                var diff = lutC - refC;
                if (diff < -th) local.LoCnt++;
                if (diff > th) local.HiCnt++;
                if (diff < local.LoPeak.Diff) local.LoPeak = (lutC, refC, diff, l, h);
                if (diff > local.HiPeak.Diff) local.HiPeak = (lutC, refC, diff, l, h);
                return local;
            },
            local => {
                lock (gate) {
                    loCnt += local.LoCnt;
                    hiCnt += local.HiCnt;
                    if (local.LoPeak.Diff < loPeak.Diff) loPeak = local.LoPeak;
                    if (local.HiPeak.Diff > hiPeak.Diff) hiPeak = local.HiPeak;
                }
            });

        (f64 Peak, f64 Ratio) lo = (loPeak.Diff / maxC, (f64)loCnt / Points.Length);
        (f64 Peak, f64 Ratio) hi = (hiPeak.Diff / maxC, (f64)hiCnt / Points.Length);
        Assert.True(lo.Peak >= -Peak && hi.Peak <= Peak && lo.Ratio + hi.Ratio <= Ratio, GenMsg());

        string GenMsg() =>
            $"输入点数  {Points.Length}\n\n"
          + $"色度容差  {Th:G4}\n"
          + $"低估点数  {loCnt,-6}  ({lo.Ratio:P})\n"
          + $"高估点数  {hiCnt,-6}  ({hi.Ratio:P})\n\n"
          + $"最大低估  {lo.Peak:G4}\n"
          + $"LutC = {loPeak.LutC}\n"
          + $"RefC = {loPeak.RefC}\n"
          + $"L = {loPeak.L}\n"
          + $"H = {loPeak.H}\n\n"
          + $"最大高估  {hi.Peak:G4}\n"
          + $"LutC = {hiPeak.LutC}\n"
          + $"RefC = {hiPeak.RefC}\n"
          + $"L = {hiPeak.L}\n"
          + $"H = {hiPeak.H}\n";
    }
}

file static class RefMaxC {
    const int Steps = 32, Iters = 19;

    public static f64 Solve(f64 l, f64 h, f64 maxL, f64 maxC, Func<Tri, Tri> toXyz) {
        if (l <= 0 || maxL <= l) return 0;

        var step = maxC / Steps;
        for (var (lo, hi) = (0d, step); lo < maxC; (lo, hi) = (hi, hi + step))
            if (!LinSRgb.Contains(toXyz(new(l, hi, h))))
                return Bisect(lo, hi, l, h, toXyz);

        return maxC;
    }

    static f64 Bisect(f64 lo, f64 hi, f64 l, f64 h, Func<Tri, Tri> toXyz) {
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
