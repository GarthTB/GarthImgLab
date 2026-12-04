namespace GarthImgLab.Models;

using System.Collections.Immutable;
using Colour;
using static Math;

sealed class Saturator: IEffect {
    public static readonly ImmutableArray<string> SpaceNames = [
        "HSV", "HSL", "CIELCh(ab)", "CIELCh(uv)", "JzCzhz", "OkLCh", "OkLCh+", "sUCS"
    ];

    readonly Func<Tri, Tri>? _adjust;

    public Saturator(string spaceName, f64 amount, bool hard, bool mask) {
        if (amount == 0) {
            _adjust = null;
            return;
        }

        var (fromRgb, toRgb, lut) = InitColourSpace(spaceName);

        var c = 1 + amount;
        var e = Pow(2 * E, -amount);
        Func<f64, f64> transfer = (amount, hard) switch {
            (< 0, true) => sat => c * sat,
            (< 0, _) or (> 0, true) => sat => Pow(sat, e),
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
    }

    public void Apply(Img img, CT ct) {
        if (_adjust is {}) img.Apply(_adjust, ct);
    }

    static f64 GetMask(Tri rgb) {
        var d = Min(rgb.Min, 1 - rgb.Max);
        return Sqrt(2 * Sqrt(d * (1 - d)));
    }

    static (Func<Tri, Tri> FromRgb, Func<Tri, Tri> ToRgb, MaxCLut? Lut)
        InitColourSpace(string name) =>
        name switch {
            "HSV" => (Hsv.FromSrgb, Hsv.ToSrgb, null),
            "HSL" => (Hsl.FromSrgb, Hsl.ToSrgb, null),
            "CIELCh(ab)" =>
                (static rgb => CieLChab.FromXyz(SRgb.ToXyz(rgb)),
                    static lch => SRgb.FromXyz(CieLChab.ToXyz(lch)), CieLChab.MaxCLut.Value),
            "CIELCh(uv)" =>
                (static rgb => CieLChuv.FromXyz(SRgb.ToXyz(rgb)),
                    static lch => SRgb.FromXyz(CieLChuv.ToXyz(lch)), CieLChuv.MaxCLut.Value),
            "JzCzhz" =>
                (static rgb => JzCzhz.FromXyz(SRgb.ToXyz(rgb)),
                    static jch => SRgb.FromXyz(JzCzhz.ToXyz(jch)), JzCzhz.MaxCLut.Value),
            "OkLCh" =>
                (static rgb => OkLCh.FromXyz(SRgb.ToXyz(rgb)),
                    static lch => SRgb.FromXyz(OkLCh.ToXyz(lch)), OkLCh.MaxCLut.Value),
            "OkLCh+" => (static rgb => OkLChP.FromXyz(SRgb.ToXyz(rgb)),
                static lch => SRgb.FromXyz(OkLChP.ToXyz(lch)), OkLChP.MaxCLut.Value),
            "sUCS" => (static rgb => SUcs.FromXyz(SRgb.ToXyz(rgb)),
                static lch => SRgb.FromXyz(SUcs.ToXyz(lch)), SUcs.MaxCLut.Value),
            _ => throw new Never()
        };
}
