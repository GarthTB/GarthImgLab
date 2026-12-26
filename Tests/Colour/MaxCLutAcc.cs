namespace Tests.Colour;

using GarthImgLab.Colour;
using Peak = (f64 LutC, f64 RefC, f64 Diff, f64 L, f64 H);

public static class MaxCLutAcc {
    const f64 Th = 5e-4, Peak = .25, Ratio = .0455; // 色度容差
    static readonly Random Rand = new(42);

    static readonly Tri[] Points = [
        ..TestData.GenRgbPoints(),
        ..Enumerable.Range(0, 1 << 18)
            .Select(static _ => new Tri(Rand.NextDouble(), Rand.NextDouble(), Rand.NextDouble()))
    ];

    [Fact] public static void OfCieLChab() => Check(CieLChab.Name);
    [Fact] public static void OfCieLChuv() => Check(CieLChuv.Name);
    [Fact] public static void OfJzCzhz() => Check(JzCzhz.Name);
    [Fact] public static void OfOkLCh() => Check(OkLCh.Name);
    [Fact] public static void OfOkLChP() => Check(OkLChP.Name);
    [Fact] public static void OfSUcs() => Check(SUcs.Name);

    static void Check(Str spaceName) {
        var space = (LChSpace)Space.Get(spaceName);

        var th = Th * space.MaxC;
        var total = Points.Length;
        int loCnt = 0, hiCnt = 0;
        Peak loPeak = new(), hiPeak = new();
        Lock gate = new();

        Parallel.For(
            0,
            total,
            static () => (LoCnt: 0, HiCnt: 0, LoPeak: new Peak(), HiPeak: new Peak()),
            (i, _, local) => {
                var (l, _, h) = space.FromSRgb(Points[i]);
                var lutC = space.GetMaxC(l, h);
                var refC = RefMaxC.Solve(l, h, space.MaxL, space.MaxC, space.ToXyz);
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

        (f64 Peak, f64 Ratio) lo = (loPeak.Diff / space.MaxC, (f64)loCnt / total);
        (f64 Peak, f64 Ratio) hi = (hiPeak.Diff / space.MaxC, (f64)hiCnt / total);
        Assert.True(-Peak <= lo.Peak && hi.Peak <= Peak && lo.Ratio + hi.Ratio <= Ratio, GenMsg());

        Str GenMsg() =>
            $"输入点数  {total}\n\n"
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
    const int Steps = 32, Iters = 14;

    public static f64 Solve(f64 l, f64 h, f64 maxL, f64 maxC, TriOp toXyz) {
        if (l <= 0 || maxL <= l) return 0;

        var cStep = maxC / Steps;
        var hi = FirstOut(cStep, maxC, l, h, toXyz);
        return Bisect(hi - cStep, hi, l, h, toXyz);
    }

    static f64 FirstOut(f64 step, f64 max, f64 l, f64 h, TriOp toXyz) {
        for (var c = step; c < max; c += step)
            if (!LinSRgb.Contains(toXyz(new(l, c, h))))
                return c;
        return max;
    }

    static f64 Bisect(f64 lo, f64 hi, f64 l, f64 h, TriOp toXyz) {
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
