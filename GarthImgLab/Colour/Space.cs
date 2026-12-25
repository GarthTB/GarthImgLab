namespace GarthImgLab.Colour;

using System.Collections.Immutable;

closed class Space {
    static readonly ImmutableArray<Space> All = [
        new CylSpace(Hsv.Name, Hsv.FromSRgb, Hsv.ToSRgb),
        new CylSpace(Hsl.Name, Hsl.FromSRgb, Hsl.ToSRgb),
        new LChSpace(CieLChab.Name, CieLChab.FromXyz, CieLChab.ToXyz, CieLChab.MaxCRgb),
        new LChSpace(CieLChuv.Name, CieLChuv.FromXyz, CieLChuv.ToXyz, CieLChuv.MaxCRgb),
        new LChSpace(JzCzhz.Name, JzCzhz.FromXyz, JzCzhz.ToXyz, JzCzhz.MaxCRgb),
        new LChSpace(OkLCh.Name, OkLCh.FromXyz, OkLCh.ToXyz, OkLCh.MaxCRgb),
        new LChSpace(OkLChP.Name, OkLChP.FromXyz, OkLChP.ToXyz, OkLChP.MaxCRgb),
        new LChSpace(SUcs.Name, SUcs.FromXyz, SUcs.ToXyz, SUcs.MaxCRgb)
    ];

    public static readonly ImmutableArray<Str> Names = [..All.Select(static s => s.Name)];
    protected abstract Str Name { get; }
    public static Space Get(Str name) => All.First(s => s.Name == name);
    public abstract Tri FromSRgb(Tri rgb);
    public abstract Tri ToSRgb(Tri t);
}

sealed class CylSpace(Str name, TriOp fromSRgb, TriOp toSRgb): Space {
    protected override Str Name => name;
    public override Tri FromSRgb(Tri rgb) => fromSRgb(rgb);
    public override Tri ToSRgb(Tri t) => toSRgb(t);
}

sealed class LChSpace: Space {
    public readonly f64 MaxL, MaxC;
    readonly TriOp _fromXyz, _toXyz, _fromSRgb, _toSRgb;
    readonly Lazy<f32[]> _maxCLut;

    public LChSpace(Str name, TriOp fromXyz, TriOp toXyz, Tri maxCRgb) {
        Name = name;
        _fromXyz = fromXyz;
        _toXyz = toXyz;
        _fromSRgb = rgb => fromXyz(SRgb.ToXyz(rgb));
        _toSRgb = lch => SRgb.FromXyz(toXyz(lch));
        MaxL = _fromSRgb(new(1, 1, 1)).C1;
        MaxC = _fromSRgb(maxCRgb).C2;
        _maxCLut = new(() => MaxCLut.Build(MaxL, MaxC, toXyz));
    }

    protected override Str Name { get; }
    public override Tri FromSRgb(Tri rgb) => _fromSRgb(rgb);
    public override Tri ToSRgb(Tri t) => _toSRgb(t);
    public Tri FromXyz(Tri rgb) => _fromXyz(rgb);
    public Tri ToXyz(Tri tri) => _toXyz(tri);
    public f64 MaxCAt(f64 l, f64 h) => MaxCLut.BiLerp(_maxCLut.Value, l / MaxL, h);
}
