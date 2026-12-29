namespace GarthImgLab.Effects;

using ImageMagick;
using ImageMagick.Drawing;
using static Math;

sealed record Decoration(
    f64 BorderLtrRatio,
    f64 BorderBtmRatio,
    MagickColor BorderC,
    Img? CaptionIcon,
    ImgInfos CaptionInfos,
    f64 CaptionHRatio,
    f64 CaptionSpacingRatio,
    Str CaptionFont,
    MagickColor CaptionC): ImgEffect, IDisposable {
    public override bool IsNoOp => BorderLtrRatio == 0 && BorderBtmRatio == 0;

    public override bool IsValid =>
        BorderLtrRatio >= 0 && BorderBtmRatio >= 0 && CaptionHRatio >= 0;

    public void Dispose() => CaptionIcon?.Dispose();

    public override void Apply(Img img) {
        u32 w = img.Width, h = img.Height;
        var shortSide = Min(w, h);
        var ltr = (int)Round(BorderLtrRatio * shortSide); // 上左右边框宽度
        var btm = (int)Round(BorderBtmRatio * shortSide); // 下边框宽度
        if (ltr < 1 && btm < 1) return;

        AddBorder(img, ltr, btm);

        var captionH = CaptionHRatio * btm;
        if (captionH < 1) return;

        using var mIcon = CaptionIcon?.CloneAndMutate(m => m.Resize(0, (u32)Round(captionH)));
        var iconW = mIcon?.Width ?? 0;
        Str[] infos = [..CaptionInfos.Get(img).Where(static s => !Str.IsNullOrWhiteSpace(s))];
        if (iconW < 1 && infos.Length < 1) return;

        var drawable = GetAdaptedDrawable(captionH, out var ascent);

        f64[] infoWs = [..infos.Select(info => MeasureText(drawable, info).TextWidth)];
        var spacing = CaptionSpacingRatio * captionH; // 图标与文本、文本与文本的水平间隔
        var captionW = (iconW, infos.Length) switch {
            (> 0, > 0) => iconW + infoWs.Sum() + infos.Length * spacing,
            (> 0, 0) => iconW,
            (0, > 0) => infoWs.Sum() + (infos.Length - 1) * spacing,
            _ => throw new Never()
        };

        var xCursor = Round(ltr + .5 * (w - captionW)); // 标注块左端位置
        var y = Round(ltr + h + .5 * (btm - captionH)); // 标注块上端位置

        if (mIcon is {} && iconW > 0) {
            img.Composite(mIcon, (int)xCursor, (int)y, CompositeOperator.Over);
            xCursor += iconW + spacing;
        }

        if (infos.Length < 1) return;
        for (var i = 0; i < infos.Length; i++) {
            drawable.Text(xCursor, y + ascent, infos[i]);
            xCursor += infoWs[i] + spacing;
        }
        drawable.Draw(img);
    }

    void AddBorder(Img img, int ltr, int btm) {
        u32 w = img.Width, h = img.Height;
        var c0 = img.BackgroundColor;
        try {
            img.BackgroundColor = BorderC;
            img.Extent(-ltr, -ltr, (u32)(w + 2 * ltr), (u32)(h + ltr + btm));
        } finally { img.BackgroundColor = c0; }
    }

    IDrawables<u16> GetAdaptedDrawable(f64 tgtH, out f64 ascent) {
        const f64 refSize = 1e3;
        var metric = MeasureText(GetDrawable(refSize), "Garth");
        var scale = tgtH / metric.TextHeight;
        ascent = metric.Ascent * scale;
        return GetDrawable(refSize * scale);
    }

    IDrawables<u16> GetDrawable(f64 size) =>
        new Drawables().Font(CaptionFont)
            .FillColor(CaptionC)
            .StrokeColor(CaptionC)
            .FontPointSize(size)
            .StrokeOpacity(new(37))
            .StrokeWidth(.05 * size);

    static ITypeMetric MeasureText(IDrawables<u16> drawable, Str s) =>
        drawable.FontTypeMetrics(s) ?? throw new InvalidOperationException("无法测量文字尺寸");
}
