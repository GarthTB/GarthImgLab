namespace Tests.Colour;

using GarthImgLab.Colour;
using Xunit;

public static class MaxCLutAcc {
    const f64 Tol = .01; // 相对色度容差
    const int Iters = 24; // 参考二分轮数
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
        var tol = Tol * maxC;

        int loCnt = 0, hiCnt = 0;
        (f64 LutC, f64 RefC, f64 Diff, f64 L, f64 H) worstLo = default, worstHi = default;

        foreach (var rgb in Points) {
            var (l, _, h) = fromXyz(SRgb.ToXyz(rgb));
            var lutC = lut[l, h];

            var refC = 0d;
            if (0 < l && l < maxL) refC = Bisect(l, h, maxC, toXyz);
            var diff = lutC - refC;

            if (diff < -tol) loCnt++;
            if (diff > tol) hiCnt++;
            if (diff < worstLo.Diff) worstLo = (lutC, refC, diff, l, h);
            if (diff > worstHi.Diff) worstHi = (lutC, refC, diff, l, h);
        }

        Assert.True(loCnt == 0 && hiCnt == 0, GenMsg());

        string GenMsg() =>
            $"输入点数  {Points.Length}\n\n"
          + $"相对色度容差  {Tol:G4}\n"
          + $"低估超差点数  {loCnt,-6}  ({(f64)loCnt / Points.Length:P})\n"
          + $"高估超差点数  {hiCnt,-6}  ({(f64)hiCnt / Points.Length:P})\n\n"
          + $"最大低估\n"
          + $"Diff / MaxC = {worstLo.Diff / maxC:G4}\n"
          + $"LutC = {worstLo.LutC}\n"
          + $"RefC = {worstLo.RefC}\n"
          + $"L = {worstLo.L}\n"
          + $"H = {worstLo.H}\n\n"
          + $"最大高估\n"
          + $"Diff / MaxC = {worstHi.Diff / maxC:G4}\n"
          + $"LutC = {worstHi.LutC}\n"
          + $"RefC = {worstHi.RefC}\n"
          + $"L = {worstHi.L}\n"
          + $"H = {worstHi.H}\n";
    }

    static f64 Bisect(f64 l, f64 h, f64 maxC, Func<Tri, Tri> toXyz) {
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
