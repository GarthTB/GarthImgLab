namespace GarthImgLab.Colour;

using System.Collections.Concurrent;

sealed class MaxCLut {
    const int Nl = 257, Nh = 1024, Iters = 16;
    const f64 HStep = 360d / Nh;

    readonly f32[] _lut;
    readonly f64 _maxL;

    public MaxCLut(f64 maxL, f64 maxC, Func<Tri, Tri> toXyz) {
        var lStep = maxL / (Nl - 1);
        var lut = new f32[Nl * Nh];

        Parallel.ForEach(
            Partitioner.Create(Nh, (Nl - 1) * Nh), // 纯黑纯白色度为 0
            rng => {
                for (var (i, end) = rng; i < end; i++) {
                    var (x, y) = Math.DivRem(i, Nh);
                    lut[i] = (f32)Bisect(x * lStep, y * HStep, maxC, toXyz);
                }
            });

        _lut = lut;
        _maxL = maxL;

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

    public f64 this[f64 l, f64 h] {
        get {
            if (l <= 0 || _maxL <= l) return 0;

            var x = l / _maxL * (Nl - 1);
            var i = (int)x;
            var t = x - i;

            var y = h * (Nh / 360d);
            var j = (int)y; // 360 出现；j=Nh
            var u = y - j;
            j &= Nh - 1; // 360 -> 0
            var j1 = (j + 1) & (Nh - 1);

            var k = i * Nh;
            var v00 = _lut[k + j];
            var v01 = _lut[k + j1];
            k += Nh;
            var v10 = _lut[k + j];
            var v11 = _lut[k + j1];

            var v0 = v00 + (v01 - v00) * u;
            var v1 = v10 + (v11 - v10) * u;
            return v0 + (v1 - v0) * t;
        }
    }
}
