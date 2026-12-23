namespace GarthImgLab.Colour;

using System.Collections.Immutable;

union Space(CylSpace, LChSpace) {
    static readonly ImmutableArray<Space> All = [
        new CylSpace("HSV", Hsv.FromSrgb, Hsv.ToSrgb),
        new CylSpace("HSL", Hsl.FromSrgb, Hsl.ToSrgb),
        new LChSpace("CIELCh(ab)", CieLChab.FromXyz, CieLChab.ToXyz, CieLChab.MaxCRgb),
        new LChSpace("CIELCh(uv)", CieLChuv.FromXyz, CieLChuv.ToXyz, CieLChuv.MaxCRgb),
        new LChSpace("JzCzhz", JzCzhz.FromXyz, JzCzhz.ToXyz, JzCzhz.MaxCRgb),
        new LChSpace("OkLCh", OkLCh.FromXyz, OkLCh.ToXyz, OkLCh.MaxCRgb),
        new LChSpace("OkLCh+", OkLChP.FromXyz, OkLChP.ToXyz, OkLChP.MaxCRgb),
        new LChSpace("sUCS", SUcs.FromXyz, SUcs.ToXyz, SUcs.MaxCRgb)
    ];

    public static readonly ImmutableArray<Str> Names = [..All.Select(static s => s.Name)];
    Str Name => this switch { CylSpace s => s.Name, LChSpace s => s.Name };
    public TriFn FromRgb => this switch { CylSpace s => s.FromRgb, LChSpace s => s.FromRgb };
    public TriFn ToRgb => this switch { CylSpace s => s.ToRgb, LChSpace s => s.ToRgb };
    public static Space Get(Str name) => All.First(s => s.Name == name);
}

sealed record CylSpace(Str Name, TriFn FromRgb, TriFn ToRgb);

sealed record LChSpace(Str Name, TriFn FromXyz, TriFn ToXyz, Tri MaxCRgb) {
    public readonly f64 MaxC = FromXyz(SRgb.ToXyz(MaxCRgb)).C2;
    public readonly f64 MaxL = FromXyz(SRgb.ToXyz(new(1, 1, 1))).C1;

    readonly Lazy<f32[]> _lut = new(() => MaxCLut.Build(
        FromXyz(SRgb.ToXyz(new(1, 1, 1))).C1,
        FromXyz(SRgb.ToXyz(MaxCRgb)).C2,
        ToXyz));

    public Tri FromRgb(Tri rgb) => FromXyz(SRgb.ToXyz(rgb));
    public Tri ToRgb(Tri lch) => SRgb.FromXyz(ToXyz(lch));

    public f64 MaxCAt(f64 l, f64 h) => _lut.Value.BiLerp(l / MaxL, h);
}
