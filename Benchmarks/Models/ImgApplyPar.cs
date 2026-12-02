namespace Benchmarks.Models;

using System.Collections.Concurrent;
using BenchmarkDotNet.Attributes;
using ImageMagick;

[MemoryDiagnoser, ThreadingDiagnoser]
public class ImgApplyPar {
    readonly Random _rand = new(42);
    [Params(64, 256, 1024, 4096)] public int A;
    [Params(3, 4)] public int Ch;

    MagickImage _img = null!;
    int _r, _b;

    [GlobalSetup]
    public void Setup() {
        _img = new();

        var data = new ushort[A * A * Ch];
        for (var i = 0; i < data.Length; i++) data[i] = (ushort)_rand.Next(Quantum.Max + 1);

        var a = (uint)A;
        var mapping = Ch == 3
            ? "RGB"
            : "RGBA";
        _img.ReadPixels(data, new PixelReadSettings(a, a, StorageType.Quantum, mapping));

        using var px = _img.GetPixels();
        _r = (int)px.GetChannelIndex(PixelChannel.Red)!.Value;
        _b = (int)px.GetChannelIndex(PixelChannel.Blue)!.Value;
    }

    [GlobalCleanup] public void Cleanup() => _img.Dispose();

    [Benchmark(Baseline = true)]
    public unsafe void SerElmIdx() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        var j = a * a * ch;
        for (var i = 0; i < j; i += ch) Swap(ptr, i + r, i + b);
    }

    [Benchmark]
    public unsafe void ParElmIdx() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.For(
            0,
            a * a,
            elm => {
                var i = elm * ch;
                Swap(ptr, i + r, i + b);
            });
    }

    [Benchmark]
    public unsafe void ParElmRngIdx() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.ForEach(
            Partitioner.Create(0, a * a),
            rng => {
                var (lower, upper) = rng;
                var i = lower * ch;
                var j = upper * ch;
                for (; i < j; i += ch) Swap(ptr, i + r, i + b);
            });
    }

    [Benchmark]
    public unsafe void ParRowIdx() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.For(
            0,
            a,
            row => {
                var i = row * a * ch;
                var j = i + a * ch;
                for (; i < j; i += ch) Swap(ptr, i + r, i + b);
            });
    }

    [Benchmark]
    public unsafe void ParRowRngIdx() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.ForEach(
            Partitioner.Create(0, a),
            rng => {
                var (lower, upper) = rng;
                var i = lower * a * ch;
                var j = upper * a * ch;
                for (; i < j; i += ch) Swap(ptr, i + r, i + b);
            });
    }

    [Benchmark]
    public unsafe void SerElmInc() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        var q = ptr + a * a * ch;
        for (; ptr < q; ptr += ch) Swap(ptr, r, b);
    }

    [Benchmark]
    public unsafe void ParElmInc() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.For(0, a * a, elm => Swap(ptr + elm * ch, r, b));
    }

    [Benchmark]
    public unsafe void ParElmRngInc() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.ForEach(
            Partitioner.Create(0, a * a),
            rng => {
                var (lower, upper) = rng;
                var p = ptr + lower * ch;
                var q = ptr + upper * ch;
                for (; p < q; p += ch) Swap(p, r, b);
            });
    }

    [Benchmark]
    public unsafe void ParRowInc() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.For(
            0,
            a,
            row => {
                var p = ptr + row * a * ch;
                var q = p + a * ch;
                for (; p < q; p += ch) Swap(p, r, b);
            });
    }

    [Benchmark]
    public unsafe void ParRowRngInc() {
        int a = A, ch = Ch, r = _r, b = _b; // 缓存
        using var pixels = _img.GetPixelsUnsafe();
        var ua = (uint)a;
        var ptr = (ushort*)pixels.GetAreaPointer(0, 0, ua, ua);

        Parallel.ForEach(
            Partitioner.Create(0, a),
            rng => {
                var (lower, upper) = rng;
                var p = ptr + lower * a * ch;
                var q = ptr + upper * a * ch;
                for (; p < q; p += ch) Swap(p, r, b);
            });
    }

    static unsafe void Swap(ushort* p, int i, int j) => (p[i], p[j]) = (p[j], p[i]);
}
