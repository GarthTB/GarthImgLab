namespace GarthImgLab.Effects;

using ImageMagick;

sealed record Border(f64 BtmRatio, f64 LtrRatio, MagickColor C): ImgEffect {
    public const Str Name = "边框";

    public override bool IsNoOp => BtmRatio == 0 && LtrRatio == 0;
    public override bool IsValid => BtmRatio >= 0 && LtrRatio >= 0;

    public override void Apply(Img img) {
        u32 w = img.Width, h = img.Height;
        var s = Math.Min(w, h);
        var btm = (int)Math.Round(BtmRatio * s);
        var ltr = (int)Math.Round(LtrRatio * s);
        if (btm == 0 && ltr == 0) return;

        var c0 = img.BackgroundColor;
        try {
            img.BackgroundColor = C;
            img.Extent(-ltr, -ltr, (u32)(w + 2 * ltr), (u32)(h + ltr + btm));
        } finally { img.BackgroundColor = c0; }
    }
}
