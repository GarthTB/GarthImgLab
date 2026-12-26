namespace GarthImgLab.Effects;

using ImageMagick;
using ImageMagick.Drawing;

static class RoundCorner {
    public const Str Name = "圆角";

    public static Action<Img>? Create(f64 rRatio, MagickColor c) {
        rRatio = Math.Clamp(rRatio, 0, .5);
        if (rRatio == 0) return null;

        return img => {
            u32 w = img.Width, h = img.Height;
            var r = rRatio * Math.Min(w, h);
            if (r < .5) return;

            var corners = (stackalloc[] {
                (-.5, -.5, 1, 1),
                (w - .5, -.5, -1, 1),
                (w - .5, h - .5, -1, -1),
                (-.5, h - .5, 1, -1)
            });

            Paths paths = new();
            foreach (var (x, y, dirX, dirY) in corners) {
                PathArc arc = new(x, y + dirY * r, r, r, 0, false, dirX * dirY < 0);
                paths.MoveToAbs(x + dirX * r, y).ArcAbs(arc).LineToAbs(x, y).Close();
            }

            var hadA = img.HasAlpha;
            try {
                paths.Drawables().FillColor(c).Draw(img); // α 通道出现
            } finally {
                if (!hadA) img.Alpha(AlphaAction.Off);
            }
        };
    }
}
