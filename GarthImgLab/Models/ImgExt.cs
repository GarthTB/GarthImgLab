namespace GarthImgLab.Models;

using Colour;
using ImageMagick;

static class ImgExt {
    extension(Img img) {
        public void ToThumb(int maxPx, CT ct) {
            var w = img.Width;
            var scale = Math.Sqrt((f64)maxPx / (w * img.Height));

            var tgtW = (uint)Math.Round(scale * w);
            if (tgtW >= w) return;

            ct.ThrowIfCancellationRequested();
            img.Resize(tgtW, 0, FilterType.RobidouxSharp);
        }

        public unsafe void Apply(Func<Tri, Tri> f, CT ct) {
            if (img.ColorSpace != ColorSpace.sRGB) throw new InvalidOperationException("不支持此色空间");

            uint w = img.Width, h = img.Height;
            var ch = (int)img.ChannelCount;
            f64 max = Quantum.Max, norm = 1d / max;

            ct.ThrowIfCancellationRequested();
            using var pixels = img.GetPixelsUnsafe();
            var ptr = (ushort*)pixels.GetAreaPointer(0, 0, w, h);

            if (w * h < 65536 || h < 64) {
                var end = w * h * ch;
                for (var i = 0; i < end; i += ch) {
                    if ((i & 1023) == 0) ct.ThrowIfCancellationRequested();
                    Tri rgb = new(ptr[i] * norm, ptr[i + 1] * norm, ptr[i + 2] * norm);
                    var (r, g, b) = f(rgb);
                    ptr[i] = (ushort)(r * max + .5);
                    ptr[i + 1] = (ushort)(g * max + .5);
                    ptr[i + 2] = (ushort)(b * max + .5);
                }
                return;
            }

            Parallel.For(
                0,
                h,
                new() { CancellationToken = ct },
                row => {
                    ct.ThrowIfCancellationRequested();
                    var p = ptr + row * w * ch;
                    var end = p + w * ch;
                    for (; p < end; p += ch) {
                        Tri rgb = new(p[0] * norm, p[1] * norm, p[2] * norm);
                        var (r, g, b) = f(rgb);
                        p[0] = (ushort)(r * max + .5);
                        p[1] = (ushort)(g * max + .5);
                        p[2] = (ushort)(b * max + .5);
                    }
                });
        }
    }
}
