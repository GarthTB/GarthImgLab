namespace Benchmarks.Models;

using System.Collections.Concurrent;
using BenchmarkDotNet.Attributes;
using ImageMagick;
using u16 = ushort;

[MemoryDiagnoser, ReturnValueValidator, ThreadingDiagnoser]
public class ImgApplyPar {
    readonly Random _rand = new(42);
    [Params(3, 4)] public int Ch;
    [Params(64, 256, 1024, 4096)] public int H;
    [Params(64, 256, 1024, 4096)] public int W;

    MagickImage _img = null!;

    [GlobalSetup]
    public void Setup() {
        var data = new u16[W * H * Ch];
        for (var i = 0; i < data.Length; i++) data[i] = (u16)_rand.Next(Quantum.Max + 1);

        var mapping = Ch == 3
            ? "RGB"
            : "RGBA";
        PixelReadSettings settings = new((uint)W, (uint)H, StorageType.Quantum, mapping);

        _img = new() { ColorSpace = ColorSpace.sRGB };
        _img.ReadPixels(data, settings);
    }

    [GlobalCleanup] public void Cleanup() => _img.Dispose();

    [Benchmark(Baseline = true)]
    public unsafe u16 SerElmIdx1() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        var iEnd = w * h * ch;
        for (var i = 0L; i < iEnd; i += ch) Swap(ptr, i, i + 2);

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 SerElmIdx2() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        var cnt = w * h;
        for (var pos = 0L; pos < cnt; pos++) {
            var i = pos * ch;
            Swap(ptr, i, i + 2);
        }

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParElmIdx() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.For(
            0,
            w * h,
            pos => {
                var i = pos * ch;
                Swap(ptr, i, i + 2);
            });

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParElmRngIdx() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.ForEach(
            Partitioner.Create(0, w * h),
            rng => {
                var (lo, hi) = rng;
                var i = lo * ch;
                var iEnd = hi * ch;
                for (; i < iEnd; i += ch) Swap(ptr, i, i + 2);
            });

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParRowIdx() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.For(
            0,
            h,
            row => {
                var i = row * w * ch;
                var iEnd = i + w * ch;
                for (; i < iEnd; i += ch) Swap(ptr, i, i + 2);
            });

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParRowRngIdx() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.ForEach(
            Partitioner.Create(0, h),
            rng => {
                var (lo, hi) = rng;
                var i = lo * w * ch;
                var iEnd = hi * w * ch;
                for (; i < iEnd; i += ch) Swap(ptr, i, i + 2);
            });

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 SerElmInc() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        var p = ptr;
        var pEnd = p + w * h * ch;
        for (; p < pEnd; p += ch) Swap(p, 0, 2);

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParElmInc() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.For(0, w * h, pos => Swap(ptr + pos * ch, 0, 2));

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParElmRngInc() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.ForEach(
            Partitioner.Create(0, w * h),
            rng => {
                var (lo, hi) = rng;
                var p = ptr + lo * ch;
                var pEnd = ptr + hi * ch;
                for (; p < pEnd; p += ch) Swap(p, 0, 2);
            });

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParRowInc() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.For(
            0,
            h,
            y => {
                var p = ptr + y * w * ch;
                var pEnd = p + w * ch;
                for (; p < pEnd; p += ch) Swap(p, 0, 2);
            });

        return ptr[1199];
    }

    [Benchmark]
    public unsafe u16 ParRowRngInc() {
        long w = W, h = H, ch = Ch; // 缓存并提升精度
        using var px = _img.GetPixelsUnsafe();
        var ptr = (u16*)px.GetAreaPointer(0, 0, (uint)w, (uint)h);

        Parallel.ForEach(
            Partitioner.Create(0, h),
            rng => {
                var (lo, hi) = rng;
                var p = ptr + lo * w * ch;
                var pEnd = ptr + hi * w * ch;
                for (; p < pEnd; p += ch) Swap(p, 0, 2);
            });

        return ptr[1199];
    }

    static unsafe void Swap(u16* p, long i, long j) => (p[i], p[j]) = (p[j], p[i]);
}
