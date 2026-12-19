namespace Tests.Models;

using System.Runtime.CompilerServices;
using ImageMagick;
using ImageMagick.Drawing;
using Xunit;
using static ImageMagick.CompositeOperator;
using static ImageMagick.MagickColors;
using static Math;
using Impl = Action<Img, ImageMagick.MagickColor, f64>;

public static class RoundCornerImpl {
    public const int W = 100, H = 80;
    const f64 D = 2; // 邻域样本距离（避免边缘过渡干扰）
    static readonly f64 Radius = .5 * Min(W, H);
    static readonly Random Rand = new(42);

    static readonly Str[] CornerHexes = ["#26AF", "#26A8", "#26A0"];
    static readonly (u16[] Rgb, u16[] Rgba) PxVals = GenPxVals();
    static readonly (int X, int Y, bool IsCorner)[] Samples = GenSamples();

    [Fact] public static void MaskOver() => Check(Impls.MaskOver, true);
    [Fact] public static void MaskTexture() => Check(Impls.MaskTexture, true);
    [Fact] public static void MaskDraw() => Check(Impls.MaskDraw, true);
    [Fact] public static void MaskColorize() => Check(Impls.MaskColorize, true);
    [Fact] public static void MaskCopyAlpha() => Check(Impls.MaskCopyAlpha, true);
    [Fact] public static void MaskEvaluate() => Check(Impls.MaskEvaluate, true);
    [Fact] public static void DstOut() => Check(Impls.DstOut, true);
    [Fact] public static void NegateCopyAlpha() => Check(Impls.NegateCopyAlpha, true);
    [Fact] public static void NegateDraw() => Check(Impls.NegateDraw, true);

    static void Check(Impl apply, bool expected, [CallerMemberName] Str name = "") {
        PixelReadSettings rgbSettings = new(W, H, StorageType.Quantum, "RGB");
        PixelReadSettings rgbaSettings = new(W, H, StorageType.Quantum, "RGBA");

        List<Str> failures = [];

        foreach (var hex in CornerHexes) {
            using Img rgbImg = new();
            rgbImg.ColorSpace = ColorSpace.sRGB;
            rgbImg.ReadPixels(PxVals.Rgb, rgbSettings);
            failures.AddRange(
                RunCase(apply, rgbImg, false, new(hex)).Select(s => $"RGB 图，色号 {hex}：\n{s}"));

            using Img rgbaImg = new();
            rgbaImg.ColorSpace = ColorSpace.sRGB;
            rgbaImg.ReadPixels(PxVals.Rgba, rgbaSettings);
            failures.AddRange(
                RunCase(apply, rgbaImg, true, new(hex)).Select(s => $"RGBA 图，色号 {hex}：\n{s}"));
        }

        var passed = failures.Count == 0;
        Assert.True(passed == expected, GenMsg());

        Str GenMsg() =>
            passed
                ? $"{name}：预期不可用，实则可用\n"
                : $"{name}：预期可用，实则不可用\n\n{Str.Join('\n', failures)}\n";
    }

    static IEnumerable<Str> RunCase(Impl apply, Img img, bool hasA, MagickColor cornerColor) {
        apply(img, cornerColor, Radius);

        var chCnt = (int)img.ChannelCount;
        if (chCnt == 4 != hasA) return ["执行操作后通道数有变\n"];

        u16 r = cornerColor.R, g = cornerColor.G, b = cornerColor.B;
        var a = (f64)cornerColor.A / Quantum.Max;
        List<Str> failures = [];
        using var px = img.GetPixels();

        foreach (var (x, y, isCorner) in Samples) {
            var i = (y * W + x) * chCnt;
            var src = hasA
                ? PxVals.Rgba[i..(i + 4)]
                : PxVals.Rgb[i..(i + 3)];
            var actual = px.GetValue(x, y)!;
            var failure = CheckPx(src, actual, isCorner);
            if (failure.Length == 0) continue;

            var pos = isCorner
                ? "角落"
                : "中央";
            failures.Add($"位于{pos}的 ({x},{y})：\n{failure}");
        }

        return [..failures];

        Str CheckPx(u16[] src, u16[] actual, bool isCorner) {
            u16 refR, refG, refB;
            if (isCorner) {
                refR = RefVal(src[0], r);
                refG = RefVal(src[1], g);
                refB = RefVal(src[2], b);
            } else {
                refR = src[0];
                refG = src[1];
                refB = src[2];
            }

            var msg = "";
            if (actual[0] != refR) msg += $"R 期望 {refR}，实际 {actual[0]}\n";
            if (actual[1] != refG) msg += $"G 期望 {refG}，实际 {actual[1]}\n";
            if (actual[2] != refB) msg += $"B 期望 {refB}，实际 {actual[2]}\n";
            if (hasA && actual[3] != src[3]) msg += $"A 期望 {src[3]}，实际 {actual[3]}\n";
            return msg;
        }

        u16 RefVal(u16 src, u16 corner) {
            var v = a * corner + (1 - a) * src;
            return (u16)(v + .5);
        }
    }

    static (u16[] Rgb, u16[] Rgba) GenPxVals() {
        var rgb = new u16[W * H * 3];
        for (var i = 0; i < rgb.Length; i++) rgb[i] = (u16)Rand.Next(Quantum.Max + 1);

        var rgba = new u16[W * H * 4];
        for (var i = 0; i < rgba.Length; i++) rgba[i] = (u16)Rand.Next(Quantum.Max + 1);
        for (var i = 3; i < rgba.Length; i += 4) rgba[i] = Quantum.Max;

        return (rgb, rgba);
    }

    static (int X, int Y, bool IsCorner)[] GenSamples() {
        var outer = (int)Round(Radius - (Radius + D) / Sqrt(2));
        var inner = (int)Round(Radius + (Radius - D) / Sqrt(2));
        return [
            (0, 0, true), // 角落
            ((int)D, (int)D, true), // 角落邻域
            (outer, outer, true), // 弧外邻域
            (inner, inner, false), // 弧内邻域
            ((int)(W / 2d - D), (int)(H / 2d - D), false), // 中央邻域
            (W / 2, H / 2, false) // 中央
        ];
    }
}

file static class Impls {
    const u32 W = RoundCornerImpl.W, H = RoundCornerImpl.H;

    public static void MaskOver(Img img, MagickColor c, f64 r) {
        using Img mask = new(Black, W, H);
        new Drawables().FillColor(White).RoundRectangle(0, 0, W, H, r, r).Draw(mask);
        img.SetWriteMask(mask); // 四角可写，中央不可写
        try {
            using Img layer = new(c, W, H);
            img.Composite(layer, Over);
        } finally { img.RemoveWriteMask(); }
    }

    public static void MaskTexture(Img img, MagickColor c, f64 r) {
        using Img mask = new(Black, W, H);
        new Drawables().FillColor(White).RoundRectangle(0, 0, W, H, r, r).Draw(mask);
        img.SetWriteMask(mask); // 四角可写，中央不可写
        try {
            using Img tile = new(c, W, H);
            img.Texture(tile);
        } finally { img.RemoveWriteMask(); }
    }

    public static void MaskDraw(Img img, MagickColor c, f64 r) {
        using Img mask = new(Black, W, H);
        new Drawables().FillColor(White).RoundRectangle(0, 0, W, H, r, r).Draw(mask);
        img.SetWriteMask(mask); // 四角可写，中央不可写
        try { new Drawables().FillColor(c).Rectangle(0, 0, W, H).Draw(img); } finally {
            img.RemoveWriteMask();
        }
    }

    public static void MaskColorize(Img img, MagickColor c, f64 r) {
        using Img mask = new(Black, W, H);
        new Drawables().FillColor(White).RoundRectangle(0, 0, W, H, r, r).Draw(mask);
        img.SetWriteMask(mask); // 四角可写，中央不可写
        try { img.Colorize(c, new(100)); } finally { img.RemoveWriteMask(); }
    }

    public static void MaskCopyAlpha(Img img, MagickColor c, f64 r) {
        using Img corners = new(c, W, H);
        corners.Alpha(AlphaAction.Set);

        using Img mask = new(White, W, H);
        new Drawables().FillColor(Black).RoundRectangle(0, 0, W, H, r, r).Draw(mask);
        corners.SetWriteMask(mask); // 中央可写，四角不可写

        using Img none = new(None, W, H);
        corners.Composite(none, CopyAlpha); // 中央变透明，只剩四角

        img.Composite(corners, Over);
    }

    public static void MaskEvaluate(Img img, MagickColor c, f64 r) {
        using Img corners = new(c, W, H);
        corners.Alpha(AlphaAction.Set);

        using Img mask = new(White, W, H);
        new Drawables().FillColor(Black).RoundRectangle(0, 0, W, H, r, r).Draw(mask);
        corners.SetWriteMask(mask); // 中央可写，四角不可写

        corners.Evaluate(Channels.Alpha, EvaluateOperator.Set, 0); // 中央变透明，只剩四角

        img.Composite(corners, Over);
    }

    public static void DstOut(Img img, MagickColor c, f64 r) {
        using Img shape = new(None, W, H);
        new Drawables().FillColor(White).RoundRectangle(0, 0, W, H, r, r).Draw(shape);

        using Img corners = new(c, W, H);
        corners.Composite(shape, CompositeOperator.DstOut); // 中央擦除，只剩四角

        img.Composite(corners, Over);
    }

    public static void NegateCopyAlpha(Img img, MagickColor c, f64 r) {
        using Img alpha = new(new MagickColor { A = (u16)~c.A }, W, H);
        new Drawables().FillColor(Black)
            .RoundRectangle(0, 0, W, H, r, r)
            .Draw(alpha); // 中央不透明，四角 α 反相
        alpha.Negate(Channels.Alpha); // 中央透明，四角 α 还原

        using Img corners = new(c, W, H);
        corners.Composite(alpha, CopyAlpha);

        img.Composite(corners, Over);
    }

    public static void NegateDraw(Img img, MagickColor c, f64 r) {
        var notA = (u16)~c.A;
        using Img corners = new(new MagickColor(c) { A = notA }, W, H);
        new Drawables().FillColor(new MagickColor(c) { A = Quantum.Max })
            .RoundRectangle(0, 0, W, H, r, r)
            .Draw(corners); // 中央不透明，四角 α 反相
        corners.Negate(Channels.Alpha); // 中央透明，四角 α 还原

        if (notA == 0) corners.Colorize(c, new(100)); // A=0 时 RGB 已被置零，重新上色

        img.Composite(corners, Over);
    }
}
