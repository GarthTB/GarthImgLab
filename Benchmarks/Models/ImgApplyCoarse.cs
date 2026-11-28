namespace Benchmarks.Models;

using BenchmarkDotNet.Attributes;
using ImageMagick;

[MemoryDiagnoser]
public class ImgApplyCoarse {
    readonly Random _rand = new(42);
    [Params(64, 256, 1024, 4096)] public uint Side;

    int _ch, _r, _b;
    MagickImage _src = null!, _working = null!;

    [GlobalSetup]
    public void Setup() {
        var data = new ushort[Side * Side * 3];
        for (var i = 0; i < data.Length; i++) data[i] = (ushort)_rand.Next(Quantum.Max);

        _src = new();
        PixelReadSettings settings = new(Side, Side, StorageType.Quantum, "RGB");
        _src.ReadPixels(data, settings);
        _working = (MagickImage)_src.CloneArea(Side, Side);

        using var px = _src.GetPixels();
        _ch = (int)px.Channels;
        _r = (int)px.GetChannelIndex(PixelChannel.Red)!.Value;
        _b = (int)px.GetChannelIndex(PixelChannel.Blue)!.Value;
    }

    [GlobalCleanup]
    public void Cleanup() {
        _src.Dispose();
        _working.Dispose();
    }

    [Benchmark]
    public void ForeachObjIndexer() {
        using var px = _working.GetPixels();
        var r = (uint)_r;
        var b = (uint)_b;
        foreach (var p in px) (p[r], p[b]) = (p[b], p[r]);
    }

    [Benchmark]
    public void GetPixelObjIndexer() {
        using var px = _working.GetPixels();
        var r = (uint)_r;
        var b = (uint)_b;
        for (var y = 0; y < Side; y++)
        for (var x = 0; x < Side; x++) {
            var p = px.GetPixel(x, y);
            (p[r], p[b]) = (p[b], p[r]);
        }
    }

    [Benchmark]
    public void GetValueSetPixel() {
        using var px = _working.GetPixels();
        for (var y = 0; y < Side; y++)
        for (var x = 0; x < Side; x++) {
            var v = px.GetValue(x, y)!;
            (v[_r], v[_b]) = (v[_b], v[_r]);
            px.SetPixel(x, y, v);
        }
    }

    [Benchmark]
    public void GetAreaSetAreaByRow() {
        using var px = _working.GetPixels();
        for (var y = 0; y < Side; y++) {
            var row = px.GetArea(0, y, Side, 1)!;
            Swap(row, _ch, _r, _b);
            px.SetArea(0, y, Side, 1, row);
        }
    }

    [Benchmark(Baseline = true)]
    public void GetValuesSetPixels() {
        using var px = _working.GetPixels();
        var vals = px.GetValues()!;
        Swap(vals, _ch, _r, _b);
        px.SetPixels(vals);
    }

    [Benchmark]
    public void GetValuesSetDoublePixels() {
        using var px = _working.GetPixels();
        var vals = px.GetValues()!;
        var d = new double[vals.Length];
        for (var i = 0; i < vals.Length; i++) d[i] = vals[i] / 65535d;
        Swap(d, _ch, _r, _b);
        px.SetDoublePixels(d);
    }

    [Benchmark]
    public void ToShortArrayImportPixels() {
        using var px = _working.GetPixels();
        var rgb = px.ToShortArray("RGB")!;
        Swap(rgb, 3, 0, 2);
        PixelImportSettings settings = new(Side, Side, StorageType.Quantum, "RGB");
        _working.ImportPixels(rgb, settings);
    }

    [Benchmark]
    public unsafe void GetAreaPointerUnsafe() {
        using var px = _working.GetPixelsUnsafe();
        var ptr = px.GetAreaPointer(0, 0, Side, Side);
        Span<ushort> span = new(ptr.ToPointer(), (int)(Side * Side * _ch)); // 落地可以不用 Span
        Swap(span, _ch, _r, _b);
    }

    static void Swap<T>(Span<T> a, int ch, int r, int b) {
        for (var i = 0; i < a.Length; i += ch) (a[i + r], a[i + b]) = (a[i + b], a[i + r]);
    }
}
