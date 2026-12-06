namespace GarthImgLab.Models;

using Colour;

sealed class Mixer(Mat rgbToRgb): IEffect {
    readonly Func<Tri, Tri>? _mix = rgbToRgb is (1, 0, 0, 0, 1, 0, 0, 0, 1)
        ? null
        : rgb => (rgbToRgb * rgb.Apply(SRgb.Decode)).Apply(SRgb.EncodeClamp);

    public void Apply(Img img, CT ct) {
        if (_mix is {}) img.Apply(_mix, ct);
    }
}
