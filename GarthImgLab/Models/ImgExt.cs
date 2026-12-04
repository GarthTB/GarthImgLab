namespace GarthImgLab.Models;

using System.Collections.Concurrent;
using Colour;
using ImageMagick;
using static Math;

static class ImgExt {
    extension(Img img) {
        public void ToThumb(int maxPx, CT ct) {
            var w = img.Width;
            var scale = Sqrt(maxPx / ((f64)w * img.Height));

            var tgtW = (uint)Round(scale * w);
            if (tgtW >= w) return;

            ct.ThrowIfCancellationRequested();
            img.Resize(tgtW, 0, FilterType.RobidouxSharp);
        }

        public unsafe void Apply(Func<Tri, Tri> f, CT ct) {
            if (img.ColorSpace != ColorSpace.sRGB)
                throw new InvalidOperationException("不支持此色空间；应为 sRGB");

            long w = img.Width, h = img.Height, ch = img.ChannelCount;
            f64 max = Quantum.Max, norm = 1 / max;

            ct.ThrowIfCancellationRequested();
            using var px = img.GetPixelsUnsafe();
            var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

            Parallel.ForEach(
                Partitioner.Create(0, w * h),
                new() { CancellationToken = ct },
                rng => {
                    var (lo, hi) = rng;
                    var i = lo * ch;
                    var iEnd = hi * ch;
                    for (; i < iEnd; i += ch) {
                        var r0 = ptr[i] * norm;
                        var g0 = ptr[i + 1] * norm;
                        var b0 = ptr[i + 2] * norm;

                        var (r1, g1, b1) = f(new(r0, g0, b0));

                        ptr[i] = (u16)Round(r1 * max);
                        ptr[i + 1] = (u16)Round(g1 * max);
                        ptr[i + 2] = (u16)Round(b1 * max);
                    }
                });
        }
    }
}
