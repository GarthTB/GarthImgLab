namespace GarthImgLab.Effects;

using ImageMagick;
using ImageMagick.Drawing;
using static Math;

sealed record Caption(
    Img? Icon,
    ImgInfos Infos,
    f64 BtmRatio,
    f64 TextRatio,
    f64 SpaceRatio,
    Str Font,
    MagickColor C): ImgEffect, IDisposable {
    public const Str Name = "标注";

    public override bool IsNoOp =>
        (Icon is null && Infos.IsEmpty) || BtmRatio == 0 || TextRatio == 0;

    public override bool IsValid => BtmRatio >= 0 && TextRatio >= 0;

    public void Dispose() => Icon?.Dispose();

    public override void Apply(Img img) {
        u32 w = img.Width, h = img.Height;
        var s = Min(w, h);
        var btm = (int)Round(BtmRatio * s);
        var tgtH = TextRatio * btm;
        if (tgtH < .5) return;

        var padding = .5 * (btm - tgtH);

        var infos = Infos.Get(img).Where(static s => !Str.IsNullOrWhiteSpace(s));
        var size = AdaptSize(Str.Join(null, infos), tgtH, out var textH, out var ascent);
        var space = SpaceRatio * textH;
    }

    IDrawables<u16> GetDrawable(f64 size) =>
        new Drawables().Font(Font)
            .FillColor(C)
            .StrokeColor(C)
            .StrokeOpacity(new(37))
            .FontPointSize(size)
            .StrokeWidth(.05 * size);

    f64 AdaptSize(Str text, f64 tgtH, out f64 textH, out f64 ascent) {
        if (Str.IsNullOrWhiteSpace(text)) {
            textH = tgtH;
            ascent = 0;
            return 0;
        }

        var size = 14d;
        for (var i = 0; i < 4; i++) {
            var m = GetDrawable(size).FontTypeMetrics(text)
                 ?? throw new InvalidOperationException("无法测量文字尺寸");
            if (Abs(m.TextHeight - tgtH) < .1 * tgtH) {
                textH = m.TextHeight;
                ascent = m.Ascent;
                return size;
            }
            size *= tgtH / m.TextHeight;
        }
        throw new InvalidOperationException("无法自动调整字号");
    }
}
