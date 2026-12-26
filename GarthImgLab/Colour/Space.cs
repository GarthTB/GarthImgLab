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
    readonly TriOp _fromXyz, _toXyz;
    readonly Lazy<f32[]> _maxCLut;

    public LChSpace(Str name, TriOp fromXyz, TriOp toXyz, Tri maxCRgb) {
        Name = name;
        _fromXyz = fromXyz;
        _toXyz = toXyz;
        MaxL = FromSRgb(new(1, 1, 1)).C1;
        MaxC = FromSRgb(maxCRgb).C2;
        _maxCLut = new(() => MaxCLut.Build(MaxL, MaxC, toXyz));
    }

    protected override Str Name { get; }
    public override Tri FromSRgb(Tri rgb) => _fromXyz(SRgb.ToXyz(rgb));
    public override Tri ToSRgb(Tri t) => SRgb.FromXyz(_toXyz(t));
    public Tri FromXyz(Tri xyz) => _fromXyz(xyz);
    public Tri ToXyz(Tri lch) => _toXyz(lch);
    public f64 GetMaxC(f64 l, f64 h) => MaxCLut.BiLerp(_maxCLut.Value, l / MaxL, h);
}
