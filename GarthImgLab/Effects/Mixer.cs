namespace GarthImgLab.Effects;

using Colour;

static class Mixer {
    public const Str Name = "通道混合";

    public static TriOp? Create(Mat rgbToRgb) =>
        rgbToRgb.IsIdentity
            ? null
            : rgb => (rgbToRgb * rgb.Apply(SRgb.Decode)).Apply(SRgb.EncodeClamp);
}
