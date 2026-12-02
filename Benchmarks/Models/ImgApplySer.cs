namespace Benchmarks.Models;

using BenchmarkDotNet.Attributes;
using ImageMagick;

[MemoryDiagnoser, ThreadingDiagnoser]
public class ImgApplySer {
    readonly Random _rand = new(42);
    [Params(64, 256, 1024, 4096)] public int A;
    [Params(3, 4)] public int Ch;

    MagickImage _img = null!;
    string _mapping = null!;
    int _r, _b;

    [GlobalSetup]
    public void Setup() {
        _img = new();
        _mapping = Ch == 3
            ? "RGB"
            : "RGBA";

        var data = new ushort[A * A * Ch];
        for (var i = 0; i < data.Length; i++) data[i] = (ushort)_rand.Next(Quantum.Max + 1);

        var a = (uint)A;
        _img.ReadPixels(data, new PixelReadSettings(a, a, StorageType.Quantum, _mapping));

        using var px = _img.GetPixels();
        _r = (int)px.GetChannelIndex(PixelChannel.Red)!.Value;
        _b = (int)px.GetChannelIndex(PixelChannel.Blue)!.Value;
    }

    [GlobalCleanup] public void Cleanup() => _img.Dispose();

    [Benchmark]
    public void ForeachObjIndexer() {
        using var px = _img.GetPixels();
        var r = (uint)_r;
        var b = (uint)_b;
        foreach (var p in px) (p[r], p[b]) = (p[b], p[r]);
    }

    [Benchmark]
    public void GetPixelObjIndexer() {
        using var px = _img.GetPixels();
        var r = (uint)_r;
        var b = (uint)_b;
        var a = A; // 缓存
        for (var y = 0; y < a; y++)
        for (var x = 0; x < a; x++) {
            var p = px.GetPixel(x, y);
            (p[r], p[b]) = (p[b], p[r]);
        }
    }

    [Benchmark]
    public void GetValueSetPixel() {
        using var px = _img.GetPixels();
        int a = A, r = _r, b = _b; // 缓存
        for (var y = 0; y < a; y++)
        for (var x = 0; x < a; x++) {
            var v = px.GetValue(x, y)!;
            (v[r], v[b]) = (v[b], v[r]);
            px.SetPixel(x, y, v);
        }
    }

    [Benchmark]
    public void GetAreaSetAreaByRow() {
        using var px = _img.GetPixels();
        var a = (uint)A;
        int ch = Ch, r = _r, b = _b; // 缓存
        for (var y = 0; y < a; y++) {
            var row = px.GetArea(0, y, a, 1)!;
            Swap(row, ch, r, b);
            px.SetArea(0, y, a, 1, row);
        }
    }

    [Benchmark(Baseline = true)]
    public void GetValuesSetPixels() {
        using var px = _img.GetPixels();
        var vals = px.GetValues()!;
        Swap(vals, Ch, _r, _b);
        px.SetPixels(vals);
    }

    [Benchmark]
    public void GetValuesSetDoublePixels() {
        using var px = _img.GetPixels();
        var uVals = px.GetValues()!;
        var dVals = new double[uVals.Length];
        var norm = 1d / Quantum.Max;
        for (var i = 0; i < uVals.Length; i++) dVals[i] = uVals[i] * norm;
        Swap(dVals, Ch, _r, _b);
        px.SetDoublePixels(dVals);
    }

    [Benchmark]
    public void ToShortArrayImportPixels() {
        using var px = _img.GetPixels();
        var vals = px.ToShortArray(_mapping)!;
        Swap(vals, Ch, _r, _b);
        var a = (uint)A;
        _img.ImportPixels(vals, new PixelImportSettings(a, a, StorageType.Quantum, _mapping));
    }

    [Benchmark]
    public unsafe void GetAreaPointerUnsafe() {
        using var px = _img.GetPixelsUnsafe();
        var a = (uint)A;
        var ptr = px.GetAreaPointer(0, 0, a, a).ToPointer();
        Span<ushort> vals = new(ptr, A * A * Ch); // 落地可以不用 Span
        Swap(vals, Ch, _r, _b);
    }

    static void Swap<T>(Span<T> a, int ch, int r, int b) {
        for (var i = 0; i < a.Length; i += ch) (a[i + r], a[i + b]) = (a[i + b], a[i + r]);
    }
}
