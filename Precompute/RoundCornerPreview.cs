#!/usr/bin/env dotnet
#:project ../GarthImgLab/GarthImgLab.csproj

using ImageMagick;
using ImageMagick.Drawing;
using Img = ImageMagick.MagickImage;

const int w = 300, h = 200;
Random rand = new(42);

var rgbData = new ushort[w * h * 3];
for (var i = 0; i < rgbData.Length; i++) rgbData[i] = (ushort)(28672 + rand.Next(8192));

var rgbaData = new ushort[w * h * 4];
for (var i = 0; i < rgbaData.Length; i++) rgbaData[i] = (ushort)(28672 + rand.Next(8192));
for (var i = 3; i < rgbaData.Length; i += 4) rgbaData[i] = Quantum.Max;

PixelReadSettings rgbSettings = new(w, h, StorageType.Quantum, "RGB");
PixelReadSettings rgbaSettings = new(w, h, StorageType.Quantum, "RGBA");

using (var img = NewImg(rgbData, rgbSettings)) await img.WriteAsync("Output/RGB.png");
using (var img = NewImg(rgbaData, rgbaSettings)) await img.WriteAsync("Output/RGBA.png");

foreach (var hex in new[] { "#26AF", "#26A8" })
foreach (var r in new[] { .25 * Math.Min(w, h), .5 * Math.Min(w, h) })
foreach (var (f, name) in new (Action<Img, MagickColor, double>, string)[] {
    (MaskOver, nameof(MaskOver)),
    (CornersAlphaFromInv, nameof(CornersAlphaFromInv)),
    (DrawPaths, nameof(DrawPaths))
}) {
    using (var img = NewImg(rgbData, rgbSettings)) {
        f(img, new(hex), r);
        await img.WriteAsync($"Output/RGB-{hex}-{r}-{name}.png");
    }
    using (var img = NewImg(rgbaData, rgbaSettings)) {
        f(img, new(hex), r);
        await img.WriteAsync($"Output/RGBA-{hex}-{r}-{name}.png");
    }
}

static Img NewImg(ushort[] data, PixelReadSettings settings) {
    Img img = new();
    img.ColorSpace = ColorSpace.sRGB;
    img.ReadPixels(data, settings);
    return img;
}

static void MaskOver(Img img, MagickColor c, double r) {
    using Img mask = new(MagickColors.Black, w, h);
    new Drawables().FillColor(MagickColors.White).RoundRectangle(0, 0, w, h, r, r).Draw(mask);

    img.SetWriteMask(mask); // 四角可写，中央不可写
    try {
        using Img layer = new(c, w, h);
        img.Composite(layer, CompositeOperator.Over);
    } finally { img.RemoveWriteMask(); }
}

static void CornersAlphaFromInv(Img img, MagickColor c, double r) {
    var notA = (ushort)~c.A;
    using Img corners = new(new MagickColor(c) { A = notA }, w, h);
    new Drawables().FillColor(MagickColors.Black)
        .RoundRectangle(0, 0, w, h, r, r)
        .Draw(corners); // 中央不透明，四角 α 反相
    corners.Negate(Channels.Alpha); // 中央透明，四角 α 还原

    if (notA == 0) corners.Colorize(c, new(100)); // α=0 时 RGB 被置零，重新上色

    img.Composite(corners, CompositeOperator.Over);
}

static void DrawPaths(Img img, MagickColor c, double r) {
    (double X, double Y, double DirX, double DirY)[] corners = [
        (0, 0, 1, 1), (w, 0, -1, 1), (w, h, -1, -1), (0, h, 1, -1)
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
