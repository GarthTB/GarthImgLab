namespace Benchmarks.Models;

using System.Globalization;
using ImageMagick;
using ImageMagick.Drawing;
using static ImageMagick.CompositeOperator;
using static ImageMagick.MagickColors;

public class RoundCorner {
    readonly Random _rand = new(42);
    [Params(3, 4)] public int Ch;
    [Params("#26AF", "#26A8")] public Str CornerHex = null!;
    [Params(256, 4096)] public u32 H;
    [Params(.25, .5)] public f64 RadiusRatio;
    [Params(256, 4096)] public u32 W;

    MagickColor _c = null!;
    u16[] _data = null!;
    f64 _r;
    PixelReadSettings _settings = null!;

    [GlobalSetup]
    public void Setup() {
        if (Ch == 3) {
            _data = new u16[W * H * 3];
            for (var i = 0; i < _data.Length; i++) _data[i] = (u16)_rand.Next(Quantum.Max + 1);
            _settings = new(W, H, StorageType.Quantum, "RGB");
        } else {
            _data = new u16[W * H * 4];
            for (var i = 0; i < _data.Length; i++) _data[i] = (u16)_rand.Next(Quantum.Max + 1);
            for (var i = 3; i < _data.Length; i += 4) _data[i] = Quantum.Max;
            _settings = new(W, H, StorageType.Quantum, "RGBA");
        }
        _c = new(CornerHex);
        _r = RadiusRatio * Math.Min(W, H);
    }

    u32 Run(Action<Img, MagickColor, f64> apply) {
        using Img img = new();
        img.ColorSpace = ColorSpace.sRGB;
        img.ReadPixels(_data, _settings);
        apply(img, _c, _r);
        return img.Width;
    }

    [Benchmark(Baseline = true)] public u32 MaskOver() => Run(Impls.MaskOver);
    [Benchmark] public u32 MaskTexture() => Run(Impls.MaskTexture);
    [Benchmark] public u32 MaskBlend() => Run(Impls.MaskBlend);
    [Benchmark] public u32 MaskDraw() => Run(Impls.MaskDraw);
    [Benchmark] public u32 MaskEvaluate() => Run(Impls.MaskEvaluate);
    [Benchmark] public u32 CornersEvaluate() => Run(Impls.CornersEvaluate);
    [Benchmark] public u32 CornersDstIn() => Run(Impls.CornersDstIn);
    [Benchmark] public u32 CornersDstOut() => Run(Impls.CornersDstOut);
    [Benchmark] public u32 CornersAlphaFromImg() => Run(Impls.CornersAlphaFromImg);
    [Benchmark] public u32 CornersAlphaFromInv() => Run(Impls.CornersAlphaFromInv);
    [Benchmark] public u32 CornersAlphaFromGrey() => Run(Impls.CornersAlphaFromGrey);
    [Benchmark] public u32 DrawPaths() => Run(Impls.DrawPaths);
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
