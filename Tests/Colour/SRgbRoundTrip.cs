namespace Tests.Colour;

using GarthImgLab.Colour;
using Xunit;
using Peak = (GarthImgLab.Colour.Tri Src, GarthImgLab.Colour.Tri Dst, f64 Max);

public static class SRgbRoundTrip {
    const f64 Th = 1e-12, Peak = 1e-11, Ratio = .0455; // RGB 容差
    static readonly Random Rand = new(42);

    static readonly Tri[] Points = [
        ..TestData.GenRgbPoints(),
        ..Enumerable.Range(0, 1 << 20)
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
        var total = Points.Length;
        int badCnt = 0, nanCnt = 0;
        Peak peak = new();
        Lock gate = new();

        Parallel.For(
            0,
            total,
            static () => (BadCnt: 0, NanCnt: 0, Peak: new Peak()),
            (i, _, local) => {
                var src = Points[i];
                var dst = roundTrip(src);
                Tri diff = new(dst.C1 - src.C1, dst.C2 - src.C2, dst.C3 - src.C3);
                var max = diff.Apply(Math.Abs).Max;
                if (f64.IsNaN(max)) {
                    local.BadCnt++;
                    local.NanCnt++;
                    return local;
                }
                if (max > Th) local.BadCnt++;
                if (max > local.Peak.Max) local.Peak = (src, dst, max);
                return local;
            },
            local => {
                lock (gate) {
                    badCnt += local.BadCnt;
                    nanCnt += local.NanCnt;
                    if (local.Peak.Max > peak.Max) peak = local.Peak;
                }
            });

        var ratio = (f64)badCnt / total;
        Assert.True(nanCnt == 0 && peak.Max <= Peak && ratio <= Ratio, GenMsg());

        string GenMsg() {
            var ((r0, g0, b0), (r1, g1, b1), max) = peak;
            f64 dr = r1 - r0, dg = g1 - g0, db = b1 - b0;
            return $"输入点数  {total}\n\n"
                 + $"RGB 容差  {Th:G4}\n"
                 + $"超差点数  {badCnt}  ({ratio:P})\n"
                 + $"NaN 点数  {nanCnt}\n\n"
                 + $"最大偏差  {max:G4}\n"
                 + $"输入  ({r0}, {g0}, {b0})\n"
                 + $"输出  ({r1}, {g1}, {b1})\n"
                 + $"偏差  ({dr}, {dg}, {db})\n";
        }
    }
}
