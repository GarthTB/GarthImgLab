namespace Tests.Colour;

using GarthImgLab.Colour;
using Xunit;
using static Math;

public static class MaxCLutNode {
    const f64 Th = .01, Peak = .1, Ratio = .01; // 色度容差

    static readonly f64[] Ls = [..Enumerable.Range(0, 513).Select(static v => (f64)v / 512)];
    static readonly f64[] Hs = [..Enumerable.Range(0, 2048).Select(static v => 360d * v / 2048)];

    static readonly Tri W = SRgb.ToXyz(new(1, 1, 1)),
        R = SRgb.ToXyz(new(1, 0, 0)),
        B = SRgb.ToXyz(new(0, 0, 1)),
        M = SRgb.ToXyz(new(1, 0, 1));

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
        (f64 LutC, f64 RefC, f64 Diff, f64 L, f64 H) loPeak = default, hiPeak = default;

        foreach (var l in Ls.Select(l => l * maxL))
        foreach (var h in Hs) {
            var lutC = lut[l, h];

            var refC = 0d;
            if (0 < l && l < maxL) refC = RefMaxC.Solve(l, h, maxC, toXyz);

            var diff = lutC - refC;
            if (diff < -th) loCnt++;
            if (diff > th) hiCnt++;
            if (diff < loPeak.Diff) loPeak = (lutC, refC, diff, l, h);
            if (diff > hiPeak.Diff) hiPeak = (lutC, refC, diff, l, h);
        }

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
    const f64 Th = .01, Peak = .1, Ratio = .01; // 色度容差
    static readonly Random Rand = new(42);

    static readonly Tri[] Points = [
        ..TestData.GenRgbPoints(),
        ..Enumerable.Range(0, 262144)
            .Select(static _ => new Tri(Rand.NextDouble(), Rand.NextDouble(), Rand.NextDouble()))
    ];

    static readonly Tri W = SRgb.ToXyz(new(1, 1, 1)),
        R = SRgb.ToXyz(new(1, 0, 0)),
        B = SRgb.ToXyz(new(0, 0, 1)),
        M = SRgb.ToXyz(new(1, 0, 1));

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

        int loCnt = 0, hiCnt = 0;
        (f64 LutC, f64 RefC, f64 Diff, f64 L, f64 H) loPeak = default, hiPeak = default;

        foreach (var rgb in Points) {
            var (l, _, h) = fromXyz(SRgb.ToXyz(rgb));
            var lutC = lut[l, h];

            var refC = 0d;
            if (0 < l && l < maxL) refC = RefMaxC.Solve(l, h, maxC, toXyz);

            var diff = lutC - refC;
            if (diff < -th) loCnt++;
            if (diff > th) hiCnt++;
            if (diff < loPeak.Diff) loPeak = (lutC, refC, diff, l, h);
            if (diff > hiPeak.Diff) hiPeak = (lutC, refC, diff, l, h);
        }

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
    const f64 K = 4, Step = 1d / (1 << 20);

    public static f64 Solve(f64 l, f64 h, f64 maxC, Func<Tri, Tri> toXyz) {
        var step = maxC * Step;
        var m0 = Margin(l, 0, h, toXyz);

        var p = maxC;
        var mp = Margin(l, p, h, toXyz);
        while (!f64.IsFinite(mp)) {
            p *= .5;
            mp = Margin(l, p, h, toXyz);
        }
        var k = K * Abs(mp - m0) / p;

        f64 c = 0, m = m0;
        while (c < maxC) {
            var d = Max(Abs(m) / k, step);
            var c1 = Min(c + d, maxC);
            var m1 = Margin(l, c1, h, toXyz);
            if (!(m1 <= 0)) return .5 * (c + c1); // NaN 出界

            k = Max(k, K * Abs(m1 - m) / (c1 - c));
            c = c1;
            m = m1;
        }

        return maxC;
    }

    static f64 Margin(f64 l, f64 c, f64 h, Func<Tri, Tri> toXyz) {
        var rgb = LinSRgb.FromXyz(toXyz(new(l, c, h)));
        return Max(rgb.Max - 1, -rgb.Min);
    }
}
