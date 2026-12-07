namespace Tests.Colour;

using System.Collections.Immutable;
using GarthImgLab.Colour;
using static Math;

static class TestData {
    const int Cnt = 262144;
    static readonly Random Rand = new(42);
    public static readonly ImmutableArray<Tri> Points = [..GenPoints()];

    static List<Tri> GenPoints() {
        List<double> anchors = [];

        const double e8 = 1d / byte.MaxValue, e16 = 1d / ushort.MaxValue, e32 = 1d / uint.MaxValue;
        anchors.AddRange(0, e32, e16, e8, .5, 1 - e8, 1 - e16, 1 - e32, 1);
        anchors.Add(.040448236277108192); // sRGB 拐点
        anchors.Add(1.055 * Pow(216d / 24389, 1 / 2.4) - .055); // CIE F/InvF 拐点

        foreach (var v in anchors.ToArray()) {
            var dec1 = BitDecrement(v);
            var dec2 = BitDecrement(dec1);
            var inc1 = BitIncrement(v);
            var inc2 = BitIncrement(inc1);
            anchors.AddRange(dec1, dec2, inc1, inc2);
        }
        anchors.RemoveAll(static v => !double.IsFinite(v) || v is < 0 or > 1);

        var points = (
            from r in anchors
            from g in anchors
            from b in anchors
            select new Tri(r, g, b)).ToList();

        while (points.Count < Cnt)
            points.Add(new(Rand.NextDouble(), Rand.NextDouble(), Rand.NextDouble()));

        return points;
    }
}
