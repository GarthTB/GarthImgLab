namespace Tests.Colour;

using GarthImgLab.Colour;
using Xunit;
using static Math;

public sealed class RoundTrip {
    const double Tol = .5 / uint.MaxValue; // sRGB 绝对容差
    const int Samples = 65536; // 随机点数；另有结构点
    readonly Tri[] _points = [..GenPoints()];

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
        var bad = 0;
        (double Diff, Tri Src, Tri Dst) worst = (0, new(), new());
        foreach (var p in _points) {
            var q = rt(p);
            Tri diff = new(p.C1 - q.C1, p.C2 - q.C2, p.C3 - q.C3);
            var max = diff.Apply(Abs).Max;
            if (!(max <= worst.Diff)) worst = (max, p, q); // !(<=) 包括 NaN
            if (!(max <= Tol)) bad++;
        }

        Assert.True(bad == 0, GenMsg());

        string GenMsg() {
            var (r0, g0, b0) = worst.Src;
            var (r1, g1, b1) = worst.Dst;
            return $"Tol={Tol:G4}，{bad}/{_points.Length} 点超差\n"
                 + $"最大偏差 {worst.Diff:R}\n"
                 + $"输入 RGB=({r0:G},{g0:G},{b0:G})\n"
                 + $"输出 RGB=({r1:G},{g1:G},{b1:G})";
        }
    }

    static IEnumerable<Tri> GenPoints() {
        double[] v = [
            0,
            1d / uint.MaxValue,
            1d / ushort.MaxValue,
            1d / byte.MaxValue,
            .5,
            1 - 1d / byte.MaxValue,
            1 - 1d / ushort.MaxValue,
            1 - 1d / uint.MaxValue,
            1,
            ..Neighbors(.040448236277108192), // sRGB 拐点
            ..Neighbors(1.055 * Pow(216d / 24389, 1 / 2.4) - .055) // CIE F/InvF 拐点
        ];
        foreach (var r in v)
        foreach (var g in v)
        foreach (var b in v)
            yield return new(r, g, b);

        Random rand = new(42);
        for (var i = 0; i < Samples; i++)
            yield return new(rand.NextDouble(), rand.NextDouble(), rand.NextDouble());

        static double[] Neighbors(double v) => [BitDecrement(v), v, BitIncrement(v)];
    }
}
