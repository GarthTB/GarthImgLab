namespace GarthImgLab.Effects;

using Colour;
using static Math;

static class Saturation {
    public const Str Name = "饱和度";

    public static TriOp? Create(Space space, f64 amount, bool hard, bool mask) {
        if (amount is < -1 or 0 or > 1) return null;

        var k = 1 + amount;
        var exp = Pow(2 * E, -amount);
        Func<f64, f64> gain = (amount, hard) switch {
            (< 0, true) => LinGain,
            (< 0, false) or (> 0, true) => PowGain,
            (> 0, false) => SmoothGain,
            _ => throw new Never()
        };

        return (space, mask) switch {
            (CylSpace s, false) => rgb => {
                if (rgb is (0, 0, 0) or (1, 1, 1)) return rgb;

                var (h, sat0, c3) = s.FromSRgb(rgb);
                var sat = gain(sat0);
                return s.ToSRgb(new(h, sat, c3));
            },
            (CylSpace s, true) => rgb => {
                if (rgb is (0, 0, 0) or (1, 1, 1)) return rgb;

                var (h, sat0, c3) = s.FromSRgb(rgb);
                var sat = gain(sat0);
                sat = sat0 + (sat - sat0) * GetMask(rgb);
                return s.ToSRgb(new(h, sat, c3));
            },
            (LChSpace s, false) => rgb => {
                if (rgb is (0, 0, 0) or (1, 1, 1)) return rgb;

                var (l, c0, h) = s.FromSRgb(rgb);
                var den = Max(c0, s.GetMaxC(l, h));
                var c = gain(c0 / den) * den;
                return s.ToSRgb(new(l, c, h));
            },
            (LChSpace s, true) => rgb => {
                if (rgb is (0, 0, 0) or (1, 1, 1)) return rgb;

                var (l, c0, h) = s.FromSRgb(rgb);
                var den = Max(c0, s.GetMaxC(l, h));
                var c = gain(c0 / den) * den;
                c = c0 + (c - c0) * GetMask(rgb);
                return s.ToSRgb(new(l, c, h));
            }
        };

        f64 LinGain(f64 c) => k * c;
        f64 PowGain(f64 c) => Pow(c, exp);

        f64 SmoothGain(f64 c) {
            var t = 1 - c;
            var tp = Pow(t, 2.8526749696370415);
            return c + amount * 2 * t * (1 - tp) / (2 - tp);
        }
    }

    static f64 GetMask(Tri rgb) {
        var d = Min(rgb.Min, 1 - rgb.Max);
        return Sqrt(2 * Sqrt(d * (1 - d)));
    }
}
