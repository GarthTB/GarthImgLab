#!/usr/bin/env dotnet
#:project ../GarthImgLab/GarthImgLab.csproj

using ImageMagick;
using ImageMagick.Drawing;
using static ImageMagick.CompositeOperator;
using static ImageMagick.MagickColors;
using f64 = double;
using u16 = ushort;
using Img = ImageMagick.MagickImage;

const int w = 80, h = 60;
Random rand = new(42);

var rgbData = new u16[w * h * 3];
for (var i = 0; i < rgbData.Length; i++) rgbData[i] = (u16)(30720 + rand.Next(4096));

var rgbaData = new u16[w * h * 4];
for (var i = 0; i < rgbaData.Length; i++) rgbaData[i] = (u16)(30720 + rand.Next(4096));
for (var i = 3; i < rgbaData.Length; i += 4) rgbaData[i] = Quantum.Max;

using (var img = NewImg(rgbData, new(w, h, StorageType.Quantum, "RGB")))
    await img.WriteAsync("Output/RGB.png");
using (var img = NewImg(rgbaData, new(w, h, StorageType.Quantum, "RGBA")))
    await img.WriteAsync("Output/RGBA.png");

foreach (var hex in new[] { "#26AF", "#26A8" })
foreach (var r in new[] { .25 * Math.Min(w, h), .5 * Math.Min(w, h) })
foreach (var (data, mapping) in new[] { (rgbData, "RGB"), (rgbaData, "RGBA") })
foreach (var (apply, name) in new[] {
    ((Action<Img, MagickColor, f64>)MaskOver, nameof(MaskOver)),
    (CornersAlphaFromInv, nameof(CornersAlphaFromInv)),
    (DrawPaths, nameof(DrawPaths))
}) {
    using var img = NewImg(data, new(w, h, StorageType.Quantum, mapping));
    apply(img, new(hex), r);
    await img.WriteAsync($"Output/{mapping}-{hex}-{r}-{name}.png");
}

static Img NewImg(u16[] data, PixelReadSettings settings) {
    Img img = new();
    img.ColorSpace = ColorSpace.sRGB;
    img.ReadPixels(data, settings);
    return img;
}

static void MaskOver(Img img, MagickColor c, f64 r) {
    uint w = img.Width, h = img.Height;

    using Img mask = new(Black, w, h);
    new Drawables().FillColor(White).RoundRectangle(0, 0, w - 1, h - 1, r, r).Draw(mask);

    img.SetWriteMask(mask); // 四角可写，中央不可写
    try {
        using Img layer = new(c, w, h);
        img.Composite(layer, Over);
    } finally { img.RemoveWriteMask(); }
}

static void CornersAlphaFromInv(Img img, MagickColor c, f64 r) {
    uint w = img.Width, h = img.Height;

    var notA = (u16)~c.A;
    using Img corners = new(new MagickColor(c) { A = notA }, w, h);
    new Drawables().FillColor(new MagickColor(c) { A = Quantum.Max })
        .RoundRectangle(0, 0, w - 1, h - 1, r, r)
        .Draw(corners); // 中央不透明，四角 α 反相
    corners.Negate(Channels.Alpha); // 中央透明，四角 α 还原

    if (notA == 0) corners.Colorize(c, new(100)); // α=0 时 RGB 被置零，重新上色

    img.Composite(corners, Over);
}

static void DrawPaths(Img img, MagickColor c, f64 r) {
    uint w = img.Width, h = img.Height;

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
