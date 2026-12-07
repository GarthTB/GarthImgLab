namespace Tests.Colour;

using GarthImgLab.Colour;
using Xunit;

public static class SRgbRoundTrip {
    const f64 Tol = 1e-11; // sRGB 分量容差
    static readonly Random Rand = new(42);

    static readonly Tri[] Points = [
        ..TestData.GenRgbPoints(),
        ..Enumerable.Range(0, 262144)
            .Select(static _ => new Tri(Rand.NextDouble(), Rand.NextDouble(), Rand.NextDouble()))
    ];

    [Fact] public static void ViaHsv() => Direct(Hsv.FromSrgb, Hsv.ToSrgb);
    [Fact] public static void ViaHsl() => Direct(Hsl.FromSrgb, Hsl.ToSrgb);
    [Fact] public static void ViaCieLChab() => ViaXyz(CieLChab.FromXyz, CieLChab.ToXyz);
    [Fact] public static void ViaCieLChuv() => ViaXyz(CieLChuv.FromXyz, CieLChuv.ToXyz);
    [Fact] public static void ViaJzCzhz() => ViaXyz(JzCzhz.FromXyz, JzCzhz.ToXyz);
    [Fact] public static void ViaOkLCh() => ViaXyz(OkLCh.FromXyz, OkLCh.ToXyz);
    [Fact] public static void ViaOkLChP() => ViaXyz(OkLChP.FromXyz, OkLChP.ToXyz);
    [Fact] public static void ViaSUcs() => ViaXyz(SUcs.FromXyz, SUcs.ToXyz);

    static void Direct(Func<Tri, Tri> fromRgb, Func<Tri, Tri> toRgb) =>
        Check(p => toRgb(fromRgb(p)));

    static void ViaXyz(Func<Tri, Tri> fromXyz, Func<Tri, Tri> toXyz) =>
        Check(p => SRgb.FromXyz(toXyz(fromXyz(SRgb.ToXyz(p)))));

    static void Check(Func<Tri, Tri> roundTrip) {
        int badCnt = 0, nanCnt = 0;
        (f64 MaxDiff, Tri Src, Tri Dst) worst = default;

        foreach (var src in Points) {
            var dst = roundTrip(src);
            Tri diff = new(src.C1 - dst.C1, src.C2 - dst.C2, src.C3 - dst.C3);
            var maxDiff = diff.Apply(Math.Abs).Max;
            if (f64.IsNaN(maxDiff)) {
                badCnt++;
                nanCnt++;
                continue;
            }
            if (maxDiff > Tol) badCnt++;
            if (maxDiff > worst.MaxDiff) worst = (maxDiff, src, dst);
        }

        Assert.True(badCnt == 0 && nanCnt == 0, GenMsg());

        string GenMsg() {
            var (maxDiff, (r0, g0, b0), (r1, g1, b1)) = worst;
            return $"输入点数  {Points.Length}\n\n"
                 + $"RGB 容差  {Tol:G4}\n"
                 + $"超差点数  {badCnt,-6}  ({(f64)badCnt / Points.Length:P})\n"
                 + $"NaN 点数  {nanCnt,-6}  ({(f64)nanCnt / Points.Length:P})\n\n"
                 + $"最大偏差  {maxDiff:G4}\n"
                 + $"输入 RGB = ({r0}, {g0}, {b0})\n"
                 + $"输出 RGB = ({r1}, {g1}, {b1})\n";
        }
    }
}
