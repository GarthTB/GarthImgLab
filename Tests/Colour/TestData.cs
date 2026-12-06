namespace Tests.Colour;

using System.Collections.Immutable;
using GarthImgLab.Colour;
using static Math;

static class TestData {
    const int Samples = 65536; // 随机点数量
    static readonly Random Rand = new(42);
    public static readonly ImmutableArray<Tri> Points = [..GenPoints()];

    static IEnumerable<Tri> GenPoints() {
        List<double> anchors = [1d / uint.MaxValue, 1d / ushort.MaxValue, 1d / byte.MaxValue];
        foreach (var v in anchors.ToArray()) anchors.Add(1 - v);

        anchors.AddRange(
            .5,
            .040448236277108192, // sRGB 拐点
            1.055 * Pow(216d / 24389, 1 / 2.4) - .055); // CIE F/InvF 拐点

        foreach (var v in anchors.ToArray()) anchors.AddRange(BitDecrement(v), BitIncrement(v));
        anchors.AddRange(0, BitIncrement(0), BitDecrement(1), 1);

        foreach (var r in anchors)
        foreach (var g in anchors)
        foreach (var b in anchors)
            yield return new(r, g, b);

        for (var i = 0; i < Samples; i++)
            yield return new(Rand.NextDouble(), Rand.NextDouble(), Rand.NextDouble());
    }
}
