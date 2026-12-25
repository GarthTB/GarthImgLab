namespace GarthImgLab.Effects;

using Colour;
using static Math;

static class Saturation {
    public const Str Name = "饱和度";

    public static TriOp? Create(Space space, f64 amount, bool hard, bool mask) {
        if (amount is < -1 or 0 or > 1) return null;

        var c = 1 + amount;
        var p = Pow(2 * E, -amount);
        Func<f64, f64> transfer = (amount, hard) switch {
            (< 0, true) => sat => c * sat,
            (< 0, _) or (> 0, true) => sat => Pow(sat, p),
            (> 0, _) => sat => {
                var t = 1 - sat;
                var tp = Pow(t, 2.8526749696370415);
                return sat + amount * 2 * t * (1 - tp) / (2 - tp);
            },
            _ => throw new Never()
        };

        return space switch {
            CylSpace s => rgb => {
                if (rgb is (0, 0, 0) or (1, 1, 1)) return rgb;

                var (c1, sat0, c3) = s.FromSRgb(rgb);
                var sat = transfer(sat0);
                if (mask) sat = sat0 + (sat - sat0) * GetMask(rgb);
                return s.ToSRgb(new(c1, sat, c3));
            },
            LChSpace s => rgb => {
                if (rgb is (0, 0, 0) or (1, 1, 1)) return rgb;

                var (c1, sat0, c3) = s.FromSRgb(rgb);
                var den = Max(sat0, s.MaxCAt(c1, c3));
                var sat = transfer(sat0 / den) * den;
                if (mask) sat = sat0 + (sat - sat0) * GetMask(rgb);
                return s.ToSRgb(new(c1, sat, c3));
            }
        };
    }

    static f64 GetMask(Tri rgb) {
        var d = Min(rgb.Min, 1 - rgb.Max);
        return Sqrt(2 * Sqrt(d * (1 - d)));
    }
}
