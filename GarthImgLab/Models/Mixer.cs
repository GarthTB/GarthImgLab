namespace GarthImgLab.Models;

using Colour;

sealed class Mixer(Mat rgbToRgb): IEffect {
    public void Apply(Img img, CT ct) {
        if (rgbToRgb is (1, 0, 0, 0, 1, 0, 0, 0, 1)) return;
        img.Apply(rgb => (rgbToRgb * rgb.Apply(SRgb.Decode)).Apply(SRgb.EncodeClamp), ct);
    }
}
