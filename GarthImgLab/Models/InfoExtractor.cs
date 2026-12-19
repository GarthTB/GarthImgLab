namespace GarthImgLab.Models;

using System.Collections.Immutable;
using System.Globalization;
using ImageMagick;
using static ImageMagick.ExifTag;

sealed class InfoExtractor(IReadOnlyList<Str> keys) {
    const Str PlaceHolder = "????";

    public static readonly ImmutableArray<Str> Properties = [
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

    readonly Func<Img, Str?[]>? _extract = keys.Count > 0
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

    public Str GetInfo(Img img, Str separator) {
        if (_extract is null) return "";

        var info = _extract(img).Select(static s => s ?? PlaceHolder);
        return Str.Join(separator, info.Where(static s => !Str.IsNullOrWhiteSpace(s)));
    }
}

file static class Fmt {
    extension(IExifProfile? exif) {
        public Str? GetExposureTime() =>
            (exif?.GetValue(ExposureTime)?.Value.ToDouble())?.FmtExposureTime();

        public Str? GetFocalLength() =>
            (exif?.GetValue(FocalLength)?.Value.ToDouble())?.FmtFocalLength();

        public Str? GetFocalLength35() =>
            ((f64?)exif?.GetValue(FocalLengthIn35mmFilm)?.Value)?.FmtFocalLength();

        public Str? GetFNumber() => (exif?.GetValue(FNumber)?.Value.ToDouble())?.FmtFNumber();

        public Str? GetIso() =>
            exif?.GetValue(ISOSpeedRatings)?.Value is [var v, ..]
                ? FmtIso(v)
                : null;

        public Str? GetDateTime() => exif?.GetValue(DateTimeOriginal)?.Value.FmtDateTime();
        public Str? GetArtist() => exif?.GetValue(Artist)?.Value;
        public Str? GetCopyright() => exif?.GetValue(Copyright)?.Value;
        public Str? GetBodyModel() => exif?.GetValue(Model)?.Value;
        public Str? GetBodyMake() => exif?.GetValue(Make)?.Value;
        public Str? GetBodySerialNum() => exif?.GetValue(SerialNumber)?.Value;
        public Str? GetLensModel() => exif?.GetValue(LensModel)?.Value;
        public Str? GetLensMake() => exif?.GetValue(LensMake)?.Value;
        public Str? GetLensSerialNum() => exif?.GetValue(LensSerialNumber)?.Value;
        public Str? GetSoftware() => exif?.GetValue(Software)?.Value;
    }

    extension(Img img) {
        public Str? GetExposureTime() =>
            (img.GetAttribute("exif:ExposureTime") ?? img.GetAttribute("dng:exposure.time"))
            .ToExposureTime()
            ?.FmtExposureTime();

        public Str? GetFocalLength() =>
            (img.GetAttribute("exif:FocalLength") ?? img.GetAttribute("dng:focal.length")).ToF64()
            ?.FmtFocalLength();

        public Str? GetFocalLength35() =>
            (img.GetAttribute("exif:FocalLengthIn35mmFilm")
          ?? img.GetAttribute("dng:focal.length.in.35mm.format")).ToF64()
            ?.FmtFocalLength();

        public Str? GetFNumber() =>
            (img.GetAttribute("exif:FNumber") ?? img.GetAttribute("dng:f.number")).ToF64()
            ?.FmtFNumber();

        public Str? GetIso() =>
            int.TryParsePartial(
                img.GetAttribute("exif:ISOSpeedRatings") ?? img.GetAttribute("dng:iso.setting"),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var v,
                out _)
                ? v.FmtIso()
                : null;

        public Str? GetDateTime() =>
            (img.GetAttribute("exif:DateTimeOriginal") ?? img.GetAttribute("dng:create.date"))
            ?.FmtDateTime();

        public Str? GetArtist() => img.GetAttribute("tiff:artist");
        public Str? GetCopyright() => img.GetAttribute("tiff:copyright");

        public Str? GetBodyModel() =>
            img.GetAttribute("dng:camera.model.name") ?? img.GetAttribute("tiff:model");

        public Str? GetBodyMake() => img.GetAttribute("dng:make") ?? img.GetAttribute("tiff:make");

        public Str? GetBodySerialNum() =>
            img.GetAttribute("exif:BodySerialNumber") ?? img.GetAttribute("dng:serial.number");

        public Str? GetLensModel() => img.GetAttribute("exif:LensModel");
        public Str? GetLensMake() => img.GetAttribute("exif:LensMake");
        public Str? GetLensSerialNum() => img.GetAttribute("exif:LensSerialNumber");

        public Str? GetSoftware() =>
            img.GetAttribute("dng:software") ?? img.GetAttribute("tiff:software");
    }

    extension(Str? s) {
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
        Str FmtExposureTime() =>
            v switch { 0 => "0 s", < .3 => $"1/{1 / v:0} s", _ => $"{v:0.#} s" };

        Str FmtFocalLength() => $"{v:0.##} mm";
        Str FmtFNumber() => $"f/{v:0.##}";
    }

    static Str FmtIso(this int v) => $"ISO {v:0}";

    static Str FmtDateTime(this Str s) =>
        s.Length switch {
            19 => $"{s[..4]}-{s[5..7]}-{s[8..]}", 25 => $"{s[..10]} {s[11..19]}", _ => s
        };
}
