namespace GarthImgLab.Models;

using ImageMagick;
using ImageMagick.Drawing;
using static Math;

static class ImgFnFac {
    public static Effect Border(f64 bRatio, f64 ltrRatio, MagickColor c) {
        if (bRatio < 0) bRatio = 0;
        if (ltrRatio < 0) ltrRatio = 0;
        if (bRatio == 0 && ltrRatio == 0) return new();

        return (Action<Img>)(img => {
            u32 w = img.Width, h = img.Height;
            var s = Min(w, h);
            var b = (int)Round(bRatio * s);
            var ltr = (int)Round(ltrRatio * s);
            if (b == 0 && ltr == 0) return;

            var c0 = img.BackgroundColor;
            try {
                img.BackgroundColor = c;
                img.Extent(-ltr, -ltr, (u32)(w + 2 * ltr), (u32)(h + ltr + b));
            } finally { img.BackgroundColor = c0; }
        });
    }

    public static Effect RoundCorner(f64 rRatio, MagickColor c) {
        rRatio = Clamp(rRatio, 0, .5);
        if (rRatio == 0) return new();

        return (Action<Img>)(img => {
            u32 w = img.Width, h = img.Height;
            var r = rRatio * Min(w, h);
            if (r < .5) return;

            Paths paths = new();
            foreach (var (x, y, dirX, dirY) in new[] {
                (-.5, -.5, 1, 1),
                (w - .5, -.5, -1, 1),
                (w - .5, h - .5, -1, -1),
                (-.5, h - .5, 1, -1)
            }) {
                PathArc arc = new(x, y + dirY * r, r, r, 0, false, dirX * dirY < 0);
                paths.MoveToAbs(x + dirX * r, y).ArcAbs(arc).LineToAbs(x, y).Close();
            }

            var hadA = img.HasAlpha;
            try {
                paths.Drawables().FillColor(c).Draw(img); // α 通道出现
            } finally {
                if (!hadA) img.Alpha(AlphaAction.Off);
            }
        });
    }
}
