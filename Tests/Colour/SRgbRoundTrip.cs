namespace Tests.Colour;

using GarthImgLab.Colour;
using Xunit;

public sealed class SRgbRoundTrip {
    const double Tol = 1e-11; // sRGB 分量容差

    [Fact] public void ViaHsv() => Direct(Hsv.FromSrgb, Hsv.ToSrgb);
    [Fact] public void ViaHsl() => Direct(Hsl.FromSrgb, Hsl.ToSrgb);
    [Fact] public void ViaCieLChab() => ViaXyz(CieLChab.FromXyz, CieLChab.ToXyz);
    [Fact] public void ViaCieLChuv() => ViaXyz(CieLChuv.FromXyz, CieLChuv.ToXyz);
    [Fact] public void ViaJzCzhz() => ViaXyz(JzCzhz.FromXyz, JzCzhz.ToXyz);
    [Fact] public void ViaOkLCh() => ViaXyz(OkLCh.FromXyz, OkLCh.ToXyz);
    [Fact] public void ViaOkLChP() => ViaXyz(OkLChP.FromXyz, OkLChP.ToXyz);
    [Fact] public void ViaSUcs() => ViaXyz(SUcs.FromXyz, SUcs.ToXyz);

    void Direct(Func<Tri, Tri> fromRgb, Func<Tri, Tri> toRgb) => Check(p => toRgb(fromRgb(p)));

    void ViaXyz(Func<Tri, Tri> fromXyz, Func<Tri, Tri> toXyz) =>
        Check(p => SRgb.FromXyz(toXyz(fromXyz(SRgb.ToXyz(p)))));

    void Check(Func<Tri, Tri> rt) {
        int badCnt = 0, nanCnt = 0;
        (double Diff, Tri Src, Tri Dst) worst = (0, new(), new());
        foreach (var src in TestData.Points) {
            var dst = rt(src);
            Tri diff = new(src.C1 - dst.C1, src.C2 - dst.C2, src.C3 - dst.C3);
            var maxDiff = diff.Apply(Math.Abs).Max;
            if (double.IsNaN(maxDiff)) {
                badCnt++;
                nanCnt++;
                continue;
            }
            if (maxDiff >= Tol) badCnt++;
            if (maxDiff > worst.Diff) worst = (maxDiff, src, dst);
        }

        Assert.True(badCnt == 0 && nanCnt == 0, GenMsg());

        string GenMsg() {
            var (r0, g0, b0) = worst.Src;
            var (r1, g1, b1) = worst.Dst;
            return $"总点数 {TestData.Points.Length}\n"
                 + $"RGB 容差 {Tol:G4}\n"
                 + $"NaN 点数 {nanCnt}\n"
                 + $"超差点数 {badCnt}\n\n"
                 + $"最大偏差 {worst.Diff:R}\n"
                 + $"输入 RGB=({r0:R},{g0:R},{b0:R})\n"
                 + $"输出 RGB=({r1:R},{g1:R},{b1:R})";
        }
    }
}
