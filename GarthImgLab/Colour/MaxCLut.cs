namespace GarthImgLab.Colour;

sealed class MaxCLut {
    const int Nl = 257, Nh = 1024, Iters = 16;
    const f64 HStep = 360d / Nh;

    readonly f32[] _lut;
    readonly f64 _maxL;

    public MaxCLut(f64 maxL, f64 maxC, Func<Tri, Tri> toXyz) {
        var lStep = maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        Parallel.For(
            Nh, // 纯黑纯白色度为 0
            Nh * (Nl - 1),
            i => {
                var (x, y) = Math.DivRem(i, Nh);
                lut[i] = (f32)Bisect(x * lStep, y * HStep, maxC, toXyz);
            });

        _lut = lut;
        _maxL = maxL;

        static f64 Bisect(f64 l, f64 h, f64 maxC, Func<Tri, Tri> toXyz) {
            f64 lo = 0, hi = maxC;
            for (var i = 0; i < Iters; i++) {
                var c = .5 * (lo + hi);
                if (SRgb.Contains(toXyz(new(l, c, h))))
                    lo = c;
                else
                    hi = c;
            }
            return lo; // 略低估
        }
    }

    public f64 this[f64 l, f64 h] {
        get {
            if (l <= 0 || l >= _maxL) return 0;

            var x = l / _maxL * (Nl - 1);
            var i = (int)x;
            var t = x - i;

            var y = h * (Nh / 360d);
            var j = (int)y; // 360 出现
            var u = y - j;

            j &= Nh - 1; // 360 -> 0
            var j1 = (j + 1) & (Nh - 1);

            var k = i * Nh;
            var v0 = _lut[k + j] + (_lut[k + j1] - _lut[k + j]) * u;
            k += Nh;
            var v1 = _lut[k + j] + (_lut[k + j1] - _lut[k + j]) * u;

            return v0 + (v1 - v0) * t;
        }
    }
}
