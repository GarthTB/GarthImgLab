namespace GarthImgLab.Effects;

using Colour;

sealed record Mixer(Mat RgbToRgb): PxEffect {
    public const Str Name = "通道混合";

    public override bool IsNoOp => RgbToRgb.IsIdentity;
    public override bool IsValid => true;

    public override Tri Apply(Tri rgb) =>
        (RgbToRgb * rgb.Apply(SRgb.Decode)).Apply(SRgb.EncodeClamp);
}
