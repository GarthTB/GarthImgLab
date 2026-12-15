namespace GarthImgLab.Models;

using System.Collections.Immutable;
using System.Globalization;
using ImageMagick;
using static ImageMagick.ExifTag;

sealed class InfoExtractor(IReadOnlyList<string> keys) {
    const string PlaceHolder = "????";

    public static readonly ImmutableArray<string> Properties = [
        "曝光时间",
        "焦距",
        "35 mm 焦距",
        "光圈 F 值",
        "ISO 感光度",
        "拍摄时间",
        "作者",
        "版权",
        "机身型号",
        "机身厂商",
        "机身序列号",
        "镜头型号",
        "镜头厂商",
        "镜头序列号",
        "软件版本"
    ];

    readonly Func<Img, string?[]>? _extract = keys.Count > 0
        ? img => {
            var exif = img.GetExifProfile();
            var info = keys.Select(key => key switch {
                "曝光时间" => exif.GetExposureTime() ?? img.GetExposureTime(),
                "焦距" => exif.GetFocalLength() ?? img.GetFocalLength(),
                "35 mm 焦距" => exif.GetFocalLength35() ?? img.GetFocalLength35(),
                "光圈 F 值" => exif.GetFNumber() ?? img.GetFNumber(),
                "ISO 感光度" => exif.GetIso() ?? img.GetIso(),
                "拍摄时间" => exif.GetDateTime() ?? img.GetDateTime(),
                "作者" => exif.GetArtist() ?? img.GetArtist(),
                "版权" => exif.GetCopyright() ?? img.GetCopyright(),
                "机身型号" => exif.GetBodyModel() ?? img.GetBodyModel(),
                "机身厂商" => exif.GetBodyMake() ?? img.GetBodyMake(),
                "机身序列号" => exif.GetBodySerialNum() ?? img.GetBodySerialNum(),
                "镜头型号" => exif.GetLensModel() ?? img.GetLensModel(),
                "镜头厂商" => exif.GetLensMake() ?? img.GetLensMake(),
                "镜头序列号" => exif.GetLensSerialNum() ?? img.GetLensSerialNum(),
                "软件版本" => exif.GetSoftware() ?? img.GetSoftware(),
                _ => key
            });
            return [..info];
        }
        : null;

    public string GetInfo(Img img, string separator) {
        if (_extract is null) return "";

        var info = _extract(img).Select(static s => s ?? PlaceHolder);
        return string.Join(separator, info.Where(static s => !string.IsNullOrWhiteSpace(s)));
    }
}

file static class Fmt {
    extension(IExifProfile? exif) {
        public string? GetExposureTime() =>
            (exif?.GetValue(ExposureTime)?.Value.ToDouble())?.FmtExposureTime();

        public string? GetFocalLength() =>
            (exif?.GetValue(FocalLength)?.Value.ToDouble())?.FmtFocalLength();

        public string? GetFocalLength35() =>
            ((f64?)exif?.GetValue(FocalLengthIn35mmFilm)?.Value)?.FmtFocalLength();

        public string? GetFNumber() => (exif?.GetValue(FNumber)?.Value.ToDouble())?.FmtFNumber();

        public string? GetIso() =>
            exif?.GetValue(ISOSpeedRatings)?.Value is [var v, ..]
                ? FmtIso(v)
                : null;

        public string? GetDateTime() => exif?.GetValue(DateTimeOriginal)?.Value.FmtDateTime();
        public string? GetArtist() => exif?.GetValue(Artist)?.Value;
        public string? GetCopyright() => exif?.GetValue(Copyright)?.Value;
        public string? GetBodyModel() => exif?.GetValue(Model)?.Value;
        public string? GetBodyMake() => exif?.GetValue(Make)?.Value;
        public string? GetBodySerialNum() => exif?.GetValue(SerialNumber)?.Value;
        public string? GetLensModel() => exif?.GetValue(LensModel)?.Value;
        public string? GetLensMake() => exif?.GetValue(LensMake)?.Value;
        public string? GetLensSerialNum() => exif?.GetValue(LensSerialNumber)?.Value;
        public string? GetSoftware() => exif?.GetValue(Software)?.Value;
    }

    extension(Img img) {
        public string? GetExposureTime() =>
            (img.GetAttribute("exif:ExposureTime") ?? img.GetAttribute("dng:exposure.time"))
            .ToExposureTime()
            ?.FmtExposureTime();

        public string? GetFocalLength() =>
            (img.GetAttribute("exif:FocalLength") ?? img.GetAttribute("dng:focal.length")).ToF64()
            ?.FmtFocalLength();

        public string? GetFocalLength35() =>
            (img.GetAttribute("exif:FocalLengthIn35mmFilm")
          ?? img.GetAttribute("dng:focal.length.in.35mm.format")).ToF64()
            ?.FmtFocalLength();

        public string? GetFNumber() =>
            (img.GetAttribute("exif:FNumber") ?? img.GetAttribute("dng:f.number")).ToF64()
            ?.FmtFNumber();

        public string? GetIso() =>
            int.TryParsePartial(
                img.GetAttribute("exif:ISOSpeedRatings") ?? img.GetAttribute("dng:iso.setting"),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var v,
                out _)
                ? v.FmtIso()
                : null;

        public string? GetDateTime() =>
            (img.GetAttribute("exif:DateTimeOriginal") ?? img.GetAttribute("dng:create.date"))
            ?.FmtDateTime();

        public string? GetArtist() => img.GetAttribute("tiff:artist");
        public string? GetCopyright() => img.GetAttribute("tiff:copyright");

        public string? GetBodyModel() =>
            img.GetAttribute("dng:camera.model.name") ?? img.GetAttribute("tiff:model");

        public string? GetBodyMake() =>
            img.GetAttribute("dng:make") ?? img.GetAttribute("tiff:make");

        public string? GetBodySerialNum() =>
            img.GetAttribute("exif:BodySerialNumber") ?? img.GetAttribute("dng:serial.number");

        public string? GetLensModel() => img.GetAttribute("exif:LensModel");
        public string? GetLensMake() => img.GetAttribute("exif:LensMake");
        public string? GetLensSerialNum() => img.GetAttribute("exif:LensSerialNumber");

        public string? GetSoftware() =>
            img.GetAttribute("dng:software") ?? img.GetAttribute("tiff:software");
    }

    extension(string? s) {
        f64? ToExposureTime() =>
            s?.Split('/', 3) switch {
                [var num, var den, ..] when num.ToF64() is {} n && den.ToF64() is {} d and > 0 =>
                    n / d,
                _ => s.ToF64()
            };

        f64? ToF64() =>
            f64.TryParsePartial(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v, out _)
                ? v
                : null;
    }

    extension(f64 v) {
        string FmtExposureTime() =>
            v switch { 0 => "0 s", < .3 => $"1/{1 / v:0} s", _ => $"{v:0.#} s" };

        string FmtFocalLength() => $"{v:0.##} mm";
        string FmtFNumber() => $"f/{v:0.##}";
    }

    static string FmtIso(this int v) => $"ISO {v:0}";

    static string FmtDateTime(this string s) =>
        s.Length switch {
            19 => $"{s[..4]}-{s[5..7]}-{s[8..]}", 25 => $"{s[..10]} {s[11..19]}", _ => s
        };
}
