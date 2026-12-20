namespace Tests.Models;

using ImageMagick;
using ImageMagick.Drawing;

public static class MagickBehavior {
    [Fact]
    public static void DrawActivatesAlphaChannel() {
        Draw(new("#26A"), new("#48C"), false, true);
        Draw(new("#26A"), new("#48C0"), false, true);
        Draw(new("#26A"), new("#48C8"), false, true);
        Draw(new("#26A"), new("#48CF"), false, true);

        Draw(new("#26A0"), new("#48C"), true, true);
        Draw(new("#26A0"), new("#48C0"), true, true);
        Draw(new("#26A0"), new("#48C8"), true, true);
        Draw(new("#26A0"), new("#48CF"), true, true);

        Draw(new("#26A8"), new("#48C"), true, true);
        Draw(new("#26A8"), new("#48C0"), true, true);
        Draw(new("#26A8"), new("#48C8"), true, true);
        Draw(new("#26A8"), new("#48CF"), true, true);

        Draw(new("#26AF"), new("#48C"), false, true);
        Draw(new("#26AF"), new("#48C0"), false, true);
        Draw(new("#26AF"), new("#48C8"), false, true);
        Draw(new("#26AF"), new("#48CF"), false, true);
    }

    static void Draw(MagickColor imgColour, MagickColor drawColour, bool hadAlpha, bool hasAlpha) {
        using Img img = new(imgColour, 8, 8);
        Assert.True(img.HasAlpha == hadAlpha, "绘制前 α 通道存在性不符合预期");
        new Drawables().FillColor(drawColour).Rectangle(0, 0, img.Width, img.Height).Draw(img);
        Assert.True(img.HasAlpha == hasAlpha, "绘制后 α 通道存在性不符合预期");
    }

    [Fact]
    public static void RgbTurns0WhenAlphaIs0() {
        using Img img1 = new(new MagickColor(100, 1000, 10000, 32768), 8, 8);
        using Img img2 = new(new MagickColor(100, 1000, 10000, 0), 8, 8);

        using (var px = img1.GetPixels()) {
            var val = px.GetValue(2, 2)!;
            Assert.True(val is [100, 1000, 10000, 32768], "绘制前 img1 不符合预期");
        }
        using (var px = img2.GetPixels()) {
            var val = px.GetValue(2, 2)!;
            Assert.True(val is [100, 1000, 10000, 0], "绘制前 img2 不符合预期");
        }

        new Drawables().FillColor(new MagickColor("#48C8")).Rectangle(0, 0, 1, 1).Draw(img1);
        new Drawables().FillColor(new MagickColor("#48C8")).Rectangle(0, 0, 1, 1).Draw(img2);

        using (var px = img1.GetPixels()) {
            var val = px.GetValue(2, 2)!;
            Assert.True(val is [100, 1000, 10000, 32768], "绘制后 img1 不符合预期");
        }
        using (var px = img2.GetPixels()) {
            var val = px.GetValue(2, 2)!;
            Assert.True(val is [0, 0, 0, 0], "绘制后 img2 不符合预期");
        }
    }
}
