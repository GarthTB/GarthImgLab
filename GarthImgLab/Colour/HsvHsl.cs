namespace GarthImgLab.Colour;

/// <summary> DOI: 10.1145/965139.807361 </summary>
static class Hsv {
    public const Str Name = "HSV";

    public static Tri FromSRgb(Tri rgb) {
        var max = rgb.Max;
        var c = max - rgb.Min;
        if (c == 0) return new(0, 0, max);

        var h = Hue.FromRgb(rgb, max, c);
        return new(h, c / max, max);
    }

    public static Tri ToSRgb(Tri hsv) {
        var (h, s, v) = hsv;
        var c = v * s;
        return Hue.ToRgb(h, c, v - c);
    }
}

/// <summary> DOI: 10.1145/800248.807362 </summary>
static class Hsl {
    public const Str Name = "HSL";

    public static Tri FromSRgb(Tri rgb) {
        var min = rgb.Min;
        var max = rgb.Max;
        var c = max - min;
        var l = .5 * (max + min); // 0 出现
        if (c == 0 || l is 0 or 1) return new(0, 0, l);

        var h = Hue.FromRgb(rgb, max, c);
        var s = c / (2 * Math.Min(l, 1 - l));
        return new(h, s, l);
    }

    public static Tri ToSRgb(Tri hsl) {
        var (h, s, l) = hsl;
        var c = 2 * Math.Min(l, 1 - l) * s;
        return Hue.ToRgb(h, c, l - .5 * c);
    }
}

file static class Hue {
    public static f64 FromRgb(Tri rgb, f64 max, f64 c) {
        var (r, g, b) = rgb;
        var h = max switch {
            _ when max <= r => (g - b) / c,
            _ when max <= g => (b - r) / c + 2,
            _ when max <= b => (r - g) / c + 4,
            _ => throw new Never()
        };
        return Polar.NormHue(60 * h);
    }

    public static Tri ToRgb(f64 h, f64 c, f64 min) {
        var seg = h / 60;
        var x = c * (1 - Math.Abs(seg % 2 - 1));
        var (r, g, b) = seg switch {
            < 1 => (c, x, 0d),
            < 2 => (x, c, 0),
            < 3 => (0, c, x),
            < 4 => (0, x, c),
            < 5 => (x, 0, c),
            < 6 => (c, 0, x),
            _ => throw new Never()
        };
        return new(r + min, g + min, b + min);
    }
}
