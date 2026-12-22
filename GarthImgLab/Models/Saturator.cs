namespace GarthImgLab.Models;

using Colour;
using static Math;

sealed class Saturator: IEffect {
    readonly Func<Tri, Tri>? _adjust;

    public Saturator(Str spaceName, f64 amount, bool hard, bool mask) {
        if (amount == 0) {
            _adjust = null;
            return;
        }

        var (_, fromRgb, toRgb, lazy) = Spaces.Get(spaceName);
        var lut = lazy?.Value;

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

        _adjust = rgb => {
            if (rgb is (0, 0, 0) or (1, 1, 1)) return rgb;

            var (c1, sat0, c3) = fromRgb(rgb);
            f64 sat;
            if (lut is null)
                sat = transfer(sat0);
            else {
                var den = Max(sat0, lut[c1, c3]);
                sat = transfer(sat0 / den) * den;
            }

            if (mask) sat = sat0 + (sat - sat0) * GetMask(rgb);
            return toRgb(new(c1, sat, c3));
        };

        static f64 GetMask(Tri rgb) {
            var d = Min(rgb.Min, 1 - rgb.Max);
            return Sqrt(2 * Sqrt(d * (1 - d)));
        }
    }

    public void Apply(Img img, CT ct) {
        if (_adjust is {}) img.Apply(_adjust, ct);
    }
}
