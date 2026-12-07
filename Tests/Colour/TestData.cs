namespace Tests.Colour;

using GarthImgLab.Colour;

static class TestData {
    public static IEnumerable<Tri> GenRgbPoints() {
        var dec = Math.BitDecrement;
        var inc = Math.BitIncrement;

        List<f64> vals = [
            .040448236277108192, // sRGB 拐点
            1.055 * Math.Pow(216d / 24389, 1 / 2.4) - .055 // CIE F/InvF 拐点
        ];
        foreach (var v in vals.ToArray())
            vals.AddRange(dec(dec(v)), dec(v), inc(v), inc(inc(v))); // 共 10

        vals.AddRange(inc(0), inc(inc(0)), dec(dec(1)), dec(1)); // 共 14

        const f64 e8 = 1d / byte.MaxValue, e16 = 1d / u16.MaxValue, e32 = 1d / uint.MaxValue;
        vals.AddRange(e32, e16, e8, 1 - e8, 1 - e16, 1 - e32); // 共 20

        for (var i = 0; i < 16; i++) vals.Add(i / 15d); // 共 36

        foreach (var r in vals)
        foreach (var g in vals)
        foreach (var b in vals)
            yield return new(r, g, b); // 共 46656
    }
}
