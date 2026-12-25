namespace GarthImgLab.Effects;

using ImageMagick;

static class Border {
    public const Str Name = "边框";

    public static Action<Img>? Create(f64 bRatio, f64 ltrRatio, MagickColor c) {
        if (bRatio < 0) bRatio = 0;
        if (ltrRatio < 0) ltrRatio = 0;
        if (bRatio == 0 && ltrRatio == 0) return null;

        return img => {
            u32 w = img.Width, h = img.Height;
            var s = Math.Min(w, h);
            var b = (int)Math.Round(bRatio * s);
            var ltr = (int)Math.Round(ltrRatio * s);
            if (b == 0 && ltr == 0) return;

            var c0 = img.BackgroundColor;
            try {
                img.BackgroundColor = c;
                img.Extent(-ltr, -ltr, (u32)(w + 2 * ltr), (u32)(h + ltr + b));
            } finally { img.BackgroundColor = c0; }
        };
    }
}
