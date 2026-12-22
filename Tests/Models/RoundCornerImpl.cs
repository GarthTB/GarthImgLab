namespace Tests.Models;

using System.Globalization;
using System.Runtime.CompilerServices;
using ImageMagick;
using ImageMagick.Drawing;
using static ImageMagick.CompositeOperator;
using static ImageMagick.MagickColors;
using static Math;
using Sample = (int X, int Y, bool IsCorner);

public static class RoundCornerImpl {
    const int W = 80, H = 60;
    const f64 D = 1.5; // 邻域样本距离（避开抗锯齿）
    static readonly Str[] CornerHexes = ["#26AF", "#26AA", "#26A5"]; // α=0 绕过
    static readonly f64[] Radii = [.25 * Min(W, H), .5 * Min(W, H)]; // r=0 绕过
    static readonly Random Rand = new(42);

    static readonly (u16[] Rgb, u16[] Rgba) Data = GenData();

    [Fact] public static void MaskOver() => Check(Impls.MaskOver, true);
    [Fact] public static void MaskTexture() => Check(Impls.MaskTexture, true);
    [Fact] public static void MaskBlend() => Check(Impls.MaskBlend, true);
    [Fact] public static void MaskDraw() => Check(Impls.MaskDraw, true);
    [Fact] public static void MaskColorize() => Check(Impls.MaskColorize, false); // Percentage 舍入
    [Fact] public static void MaskEvaluate() => Check(Impls.MaskEvaluate, true);
    [Fact] public static void CornersCopyAlpha() => Check(Impls.CornersCopyAlpha, false); // 除法误差
    [Fact] public static void CornersEvaluate() => Check(Impls.CornersEvaluate, true);
    [Fact] public static void CornersDstIn() => Check(Impls.CornersDstIn, true);
    [Fact] public static void CornersDstOut() => Check(Impls.CornersDstOut, true);
    [Fact] public static void CornersAlphaFromImg() => Check(Impls.CornersAlphaFromImg, true);
    [Fact] public static void CornersAlphaFromInv() => Check(Impls.CornersAlphaFromInv, true);
    [Fact] public static void CornersAlphaFromGrey() => Check(Impls.CornersAlphaFromGrey, true);
    [Fact] public static void DrawPaths() => Check(Impls.DrawPaths, true);

    static void Check(
        Action<Img, MagickColor, f64> apply,
        bool expected,
        [CallerMemberName] Str name = "") {
        List<Str> failures = [];

        foreach (var hex in CornerHexes)
        foreach (var radius in Radii)
        foreach (var (data, mapping) in new[] { (Data.Rgb, "RGB"), (Data.Rgba, "RGBA") }) {
            using Img img = new();
            img.ColorSpace = ColorSpace.sRGB;
            img.ReadPixels(data, new PixelReadSettings(W, H, StorageType.Quantum, mapping));

            apply(img, new(hex), radius);

            failures.AddRange(
                RunCase(img, mapping == "RGBA", new(hex), GenSamples(radius))
                    .Select(s => $"{mapping} 图，色号 {hex}：\n{s}"));
        }

        var passed = failures.Count == 0;
        Assert.True(passed == expected, GenMsg());

        Str GenMsg() =>
            passed
                ? $"{name}：预期不可用，实则可用\n"
                : $"{name}：预期可用，实则不可用\n\n{Str.Join('\n', failures)}\n";
    }

    static IEnumerable<Str> RunCase(Img img, bool hasA, MagickColor colour, Sample[] samples) {
        var chCnt = (int)img.ChannelCount;
        if (chCnt == 4 != hasA) {
            yield return "执行操作后通道数有变\n";
            yield break;
        }

        using var px = img.GetPixels();
        foreach (var (x, y, isCorner) in samples) {
            var i = (y * W + x) * chCnt;
            var src = hasA
                ? Data.Rgba[i..(i + 4)]
                : Data.Rgb[i..(i + 3)];
            var actual = px.GetValue(x, y)!;

            var failure = CheckPx(src, actual, isCorner);
            if (failure.Length == 0) continue;

            var pos = isCorner
                ? "角落"
                : "中央";
            yield return $"位于{pos}的 ({x},{y})：\n{failure}";
        }

        Str CheckPx(u16[] src, u16[] actual, bool isCorner) {
            var msg = "";

            for (var i = 0; i < 3; i++) {
                var cornerVal = i switch {
                    0 => colour.R, 1 => colour.G, 2 => colour.B, _ => throw new Never()
                };
                var refVal = isCorner
                    ? RefVal(src[i], cornerVal)
                    : src[i];
                if (actual[i] == refVal) continue;

                var chName = i switch { 0 => 'R', 1 => 'G', 2 => 'B', _ => throw new Never() };
                msg += $"{chName} 期望 {refVal}，实际 {actual[i]}\n";
            }

            if (hasA && actual[3] != src[3]) msg += $"α 期望 {src[3]}，实际 {actual[3]}\n";

            return msg;
        }

        u16 RefVal(u16 src, u16 corner) {
            var t = (f64)colour.A / Quantum.Max;
            var v = t * corner + (1 - t) * src;
            return (u16)(v + .5);
        }
    }

    static (u16[] Rgb, u16[] Rgba) GenData() {
        var rgb = new u16[W * H * 3];
        for (var i = 0; i < rgb.Length; i++) rgb[i] = (u16)Rand.Next(Quantum.Max + 1);

        var rgba = new u16[W * H * 4];
        for (var i = 0; i < rgba.Length; i++) rgba[i] = (u16)Rand.Next(Quantum.Max + 1);
        for (var i = 3; i < rgba.Length; i += 4) rgba[i] = Quantum.Max;

        return (rgb, rgba);
    }

    static Sample[] GenSamples(f64 radius) {
        var outer = (int)Round(radius - (radius + D) / Sqrt(2));
        var inner = (int)Round(radius + (radius - D) / Sqrt(2));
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
    public static void MaskOver(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img mask = new(Black, w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        img.SetWriteMask(mask); // 四角可写，中央不可写
        try {
            using Img layer = new(c, w, h);
            img.Composite(layer, Over);
        } finally { img.RemoveWriteMask(); }
    }

    public static void MaskTexture(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img mask = new(Black, w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        img.SetWriteMask(mask); // 四角可写，中央不可写
        try {
            using Img tile = new(c, w, h);
            img.Texture(tile);
        } finally { img.RemoveWriteMask(); }
    }

    public static void MaskBlend(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img mask = new(Black, w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        img.SetWriteMask(mask); // 四角可写，中央不可写
        try {
            using Img layer = new(new MagickColor(c) { A = Quantum.Max }, w, h);
            var args = (100d * c.A / Quantum.Max).ToString("R", CultureInfo.InvariantCulture);
            img.Composite(layer, Blend, args);
        } finally { img.RemoveWriteMask(); }
    }

    public static void MaskDraw(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img mask = new(Black, w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        var hadAlpha = img.HasAlpha;
        img.Alpha(AlphaAction.Set); // 确保有 α 承载蒙版和绘制
        img.SetWriteMask(mask); // 四角可写，中央不可写
        try { new Drawables().FillColor(c).Rectangle(0, 0, w - 1, h - 1).Draw(img); } finally {
            img.RemoveWriteMask();
            if (!hadAlpha) img.Alpha(AlphaAction.Off);
        }
    }

    public static void MaskColorize(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img mask = new(Black, w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        img.SetWriteMask(mask); // 四角可写，中央不可写
        try { img.Colorize(c, new(100d * c.A / Quantum.Max)); } finally { img.RemoveWriteMask(); }
    }

    public static void MaskEvaluate(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        var notA = (u16)~c.A;
        using Img mask = new(new MagickColor(notA, notA, notA), w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        img.SetWriteMask(mask); // 四角可写，中央不可写
        try {
            img.Evaluate(Channels.Red, EvaluateOperator.Set, c.R);
            img.Evaluate(Channels.Green, EvaluateOperator.Set, c.G);
            img.Evaluate(Channels.Blue, EvaluateOperator.Set, c.B);
        } finally { img.RemoveWriteMask(); }
    }

    public static void CornersCopyAlpha(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img mask = new(White, w, h);
        new Drawables().FillColor(Black).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        using Img corners = new(c, w, h);
        corners.SetWriteMask(mask); // 中央可写，四角不可写
        using (Img none = new(None, w, h)) corners.Composite(none, CopyAlpha); // 中央变透明，只剩四角
        corners.RemoveWriteMask();
        corners.Alpha(AlphaAction.Disassociate); // 去除预乘

        img.Composite(corners, Over);
    }

    public static void CornersEvaluate(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img mask = new(White, w, h);
        new Drawables().FillColor(Black).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

        using Img corners = new(c, w, h);
        corners.Alpha(AlphaAction.Set); // 确保有 α 承载蒙版和求值
        corners.SetWriteMask(mask); // 中央可写，四角不可写
        corners.Evaluate(Channels.Alpha, EvaluateOperator.Set, 0); // 中央变透明，只剩四角

        img.Composite(corners, Over);
    }

    public static void CornersDstIn(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img shape = new(None, w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(shape);
        shape.Negate(Channels.Alpha);

        using Img corners = new(c, w, h);
        corners.Alpha(AlphaAction.Set); // 确保有 α 承载合成
        corners.Composite(shape, DstIn); // 中央擦除，只剩四角

        img.Composite(corners, Over);
    }

    public static void CornersDstOut(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img shape = new(None, w, h);
        new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(shape);

        using Img corners = new(c, w, h);
        corners.Alpha(AlphaAction.Set); // 确保有 α 承载合成
        corners.Composite(shape, DstOut); // 中央擦除，只剩四角

        img.Composite(corners, Over);
    }

    public static void CornersAlphaFromImg(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img alpha = new(new MagickColor { A = (u16)~c.A }, w, h);
        new Drawables().FillColor(Black)
            .RoundRectangle(0, 0, w - 1, h - 1, r, r)
            .Draw(alpha); // 中央不透明，四角 α 反相
        alpha.Negate(Channels.Alpha); // 中央透明，四角 α 还原

        using Img corners = new(c, w, h);
        corners.Composite(alpha, CopyAlpha);

        img.Composite(corners, Over);
    }

    public static void CornersAlphaFromInv(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        var notA = (u16)~c.A;
        using Img corners = new(new MagickColor(c) { A = notA }, w, h);
        new Drawables().FillColor(new MagickColor(c) { A = Quantum.Max })
            .RoundRectangle(0, 0, w - 1, h - 1, r, r)
            .Draw(corners); // 中央不透明，四角 α 反相
        corners.Negate(Channels.Alpha); // 中央透明，四角 α 还原

        if (notA == 0) corners.Colorize(c, new(100)); // α=0 时 RGB 被置零，重新上色

        img.Composite(corners, Over);
    }

    public static void CornersAlphaFromGrey(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        using Img grey = new(new MagickColor(c.A, c.A, c.A), w, h);
        new Drawables().FillColor(Black)
            .RoundRectangle(0, 0, w - 1, h - 1, r, r)
            .Draw(grey); // 中央黑，四角灰（灰度为原 α 值）
        grey.Alpha(AlphaAction.Copy); // 中央透明，四角按 α 值

        using Img corners = new(c, w, h);
        corners.Composite(grey, CopyAlpha);

        img.Composite(corners, Over);
    }

    public static void DrawPaths(Img img, MagickColor c, f64 r) {
        u32 w = img.Width, h = img.Height;

        (f64 X, f64 Y, f64 DirX, f64 DirY)[] corners = [
            (-.5, -.5, 1, 1), (w - .5, -.5, -1, 1), (w - .5, h - .5, -1, -1), (-.5, h - .5, 1, -1)
        ];
        var paths = new Drawables().FillColor(c).Paths();
        foreach (var (x, y, dirX, dirY) in corners)
            paths.MoveToAbs(x + dirX * r, y)
                .ArcAbs(new PathArc(x, y + dirY * r, r, r, 0, false, dirX * dirY < 0))
                .LineToAbs(x, y)
                .Close();

        var hadAlpha = img.HasAlpha;
        try {
            paths.Drawables().Draw(img); // α 通道出现
        } finally {
            if (!hadAlpha) img.Alpha(AlphaAction.Off);
        }
    }
}
