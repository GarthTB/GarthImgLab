namespace GarthImgLab.Colour;

using System.Collections.Immutable;

sealed record Space(Str Name, Func<Tri, Tri> FromRgb, Func<Tri, Tri> ToRgb, Lazy<MaxCLut>? Lut);

static class Spaces {
    static readonly ImmutableArray<Space> All = [
        new("HSV", Hsv.FromSrgb, Hsv.ToSrgb, null),
        new("HSL", Hsl.FromSrgb, Hsl.ToSrgb, null),
        ViaXyz("CIELCh(ab)", CieLChab.FromXyz, CieLChab.ToXyz, CieLChab.MaxCLut),
        ViaXyz("CIELCh(uv)", CieLChuv.FromXyz, CieLChuv.ToXyz, CieLChuv.MaxCLut),
        ViaXyz("JzCzhz", JzCzhz.FromXyz, JzCzhz.ToXyz, JzCzhz.MaxCLut),
        ViaXyz("OkLCh", OkLCh.FromXyz, OkLCh.ToXyz, OkLCh.MaxCLut),
        ViaXyz("OkLCh+", OkLChP.FromXyz, OkLChP.ToXyz, OkLChP.MaxCLut),
        ViaXyz("sUCS", SUcs.FromXyz, SUcs.ToXyz, SUcs.MaxCLut)
    ];

    public static readonly ImmutableArray<Str> Names = [..All.Select(static s => s.Name)];
    public static Space Get(Str name) => All.First(s => s.Name == name);

    static Space ViaXyz(
        Str name,
        Func<Tri, Tri> fromXyz,
        Func<Tri, Tri> toXyz,
        Lazy<MaxCLut> lut) =>
        new(name, rgb => fromXyz(SRgb.ToXyz(rgb)), lch => SRgb.FromXyz(toXyz(lch)), lut);
}
