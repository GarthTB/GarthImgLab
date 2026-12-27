namespace GarthImgLab.Effects;

using ImageMagick;
using ImageMagick.Drawing;

sealed record RoundCorner(f64 RRatio, MagickColor C): ImgEffect {
    public const Str Name = "圆角";

    public override bool IsNoOp => RRatio == 0;
    public override bool IsValid => RRatio is >= 0 and <= .5;

    public override void Apply(Img img) {
        u32 w = img.Width, h = img.Height;
        var r = RRatio * Math.Min(w, h);
        if (r < .5) return;

        var corners = (stackalloc[] {
            (-.5, -.5, 1, 1), (w - .5, -.5, -1, 1), (w - .5, h - .5, -1, -1), (-.5, h - .5, 1, -1)
        });

        Paths paths = new();
        foreach (var (x, y, dirX, dirY) in corners) {
            PathArc arc = new(x, y + dirY * r, r, r, 0, false, dirX * dirY < 0);
            paths.MoveToAbs(x + dirX * r, y).ArcAbs(arc).LineToAbs(x, y).Close();
        }

        var hadA = img.HasAlpha;
        try {
            paths.Drawables().FillColor(C).Draw(img); // α 通道出现
        } finally {
            if (!hadA) img.Alpha(AlphaAction.Off);
        }
    }
}
