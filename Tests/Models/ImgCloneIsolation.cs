namespace Tests.Models;

using ImageMagick;
using Xunit;

public sealed class ImgCloneIsolation {
    [Theory, InlineData(64), InlineData(256), InlineData(1024), InlineData(4096), InlineData(16384)]
    public static void CloneArea(uint side) => Check(side, i => i.CloneArea(side, side), true);

    [Theory, InlineData(64), InlineData(256), InlineData(1024), InlineData(4096), InlineData(16384)]
    public static void Clone(uint side) => Check(side, static i => i.Clone(), false);

    static unsafe void Check(
        uint side,
        Func<MagickImage, IMagickImage<ushort>> clone,
        bool isolated) {
        using var src = Source(side);

        var unmod = Read(src);
        ushort[] mod = [..unmod];
        for (var i = 0; i < mod.Length; i++) mod[i] /= 2;

        using var dst = (MagickImage)clone(src);
        using (var px = dst.GetPixelsUnsafe()) {
            var p = (ushort*)px.GetAreaPointer(0, 0, side, side);
            for (var i = 0; i < mod.Length; i++) p[i] /= 2;
        }

        if (isolated)
            Assert.True(Read(src).AsSpan().SequenceEqual(unmod), "原图意外被改");
        else
            Assert.True(Read(src).AsSpan().SequenceEqual(mod), "原图意外维持");
        Assert.True(Read(dst).AsSpan().SequenceEqual(mod), "新图意外维持");
    }

    static MagickImage Source(uint side) {
        Random rand = new(42);
        var data = new ushort[side * side * 3];
        for (var i = 0; i < data.Length; i++) data[i] = (ushort)rand.Next(1, 65536);

        MagickImage img = new();
        PixelReadSettings settings = new(side, side, StorageType.Quantum, "RGB");
        img.ReadPixels(data, settings);
        return img;
    }

    static ushort[] Read(MagickImage img) {
        using var px = img.GetPixels();
        return px.GetValues()!;
    }
}
