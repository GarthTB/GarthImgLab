namespace GarthImgLab.Models;

using ImageMagick;
using ImageMagick.Drawing;
using static Math;

sealed class Framer(f64 bRatio, f64 ltrRatio, f64 rRatio, MagickColor c): IEffect {
    public void Apply(Img img, CT ct) {
        AddCorners(img);
        ct.ThrowIfCancellationRequested();
        AddFrame(img);
    }

    void AddCorners(Img img) {
        u32 w = img.Width, h = img.Height;
        var r = .5 * rRatio * Min(w, h);
        if (r == 0) return;

        Paths paths = new();
        foreach (var (x, y, dirX, dirY) in new[] {
            (-.5, -.5, 1, 1), (w - .5, -.5, -1, 1), (w - .5, h - .5, -1, -1), (-.5, h - .5, 1, -1)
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
    }

    void AddFrame(Img img) {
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
    }
}
