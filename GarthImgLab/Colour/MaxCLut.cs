namespace GarthImgLab.Colour;

static class MaxCLut {
    const int Nl = 513, Nh = 2048, CSteps = 32, Iters = 14;
    const f64 HStep = 360d / Nh;

    public static f32[] Build(f64 maxL, f64 maxC, TriFn toXyz) {
        var lStep = maxL / (Nl - 1);
        var cStep = maxC / CSteps;
        var lut = new f32[Nl * Nh];

        Parallel.For(Nh, Nh * (Nl - 1), SolveMaxC); // 纯黑纯白色度为 0

        return lut;

        void SolveMaxC(int i) {
            var (x, y) = Math.DivRem(i, Nh);
            var l = x * lStep;
            var h = y * HStep;
            var hi = FirstOut(cStep, maxC, l, h, toXyz);
            lut[i] = (f32)Bisect(hi - cStep, hi, l, h, toXyz);
        }
    }

    public static f64 BiLerp(this f32[] lut, f64 normL, f64 h) {
        if (normL is <= 0 or >= 1) return 0;

        var x = normL * (Nl - 1);
        var i = (int)x;
        var t = x - i;

        var y = h * (Nh / 360d);
        var j = (int)y; // 360 出现；j=Nh
        var u = y - j;
        j &= Nh - 1; // 360 -> 0
        var j1 = (j + 1) & (Nh - 1);

        var k = i * Nh;
        var v00 = lut[k + j];
        var v01 = lut[k + j1];
        k += Nh;
        var v10 = lut[k + j];
        var v11 = lut[k + j1];

        var v0 = v00 + (v01 - v00) * u;
        var v1 = v10 + (v11 - v10) * u;
        return v0 + (v1 - v0) * t;
    }

    static f64 FirstOut(f64 step, f64 max, f64 l, f64 h, TriFn toXyz) {
        for (var c = step; c < max; c += step)
            if (!LinSRgb.Contains(toXyz(new(l, c, h))))
                return c;
        return max;
    }

    static f64 Bisect(f64 lo, f64 hi, f64 l, f64 h, TriFn toXyz) {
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
