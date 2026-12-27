namespace GarthImgLab.Effects;

using System.Collections.Immutable;
using System.Globalization;
using ImageMagick;
using static System.Globalization.CultureInfo;
using static ImageMagick.ExifTag;

public sealed class ImgInfos(IEnumerable<Str> keys) {
    const Str PlaceHolder = "????";

    static readonly ImmutableArray<Extractor> Extractors = [
        new("曝光时间", Exif.GetExposureTime, ImgAttr.GetExposureTime),
        new("焦距", Exif.GetFocalLength, ImgAttr.GetFocalLength),
        new("35 mm 焦距", Exif.GetFocalLength35, ImgAttr.GetFocalLength35),
        new("光圈 F 值", Exif.GetFNumber, ImgAttr.GetFNumber),
        new("ISO 感光度", Exif.GetIso, ImgAttr.GetIso),
        new("拍摄时间", Exif.GetDateTime, ImgAttr.GetDateTime),
        new("作者", Exif.GetArtist, ImgAttr.GetArtist),
        new("版权", Exif.GetCopyright, ImgAttr.GetCopyright),
        new("机身型号", Exif.GetBodyModel, ImgAttr.GetBodyModel),
        new("机身厂商", Exif.GetBodyMake, ImgAttr.GetBodyMake),
        new("机身序列号", Exif.GetBodySerialNum, ImgAttr.GetBodySerialNum),
        new("镜头型号", Exif.GetLensModel, ImgAttr.GetLensModel),
        new("镜头厂商", Exif.GetLensMake, ImgAttr.GetLensMake),
        new("镜头序列号", Exif.GetLensSerialNum, ImgAttr.GetLensSerialNum),
        new("软件版本", Exif.GetSoftware, ImgAttr.GetSoftware)
    ];

    public static readonly ImmutableArray<Str> ExtractorNames = [
        ..Extractors.Select(static s => s.Name)
    ];

    readonly ImmutableArray<ImgInfo> _imgInfos = [
        ..keys.Select(static k => Extractors.FirstOrDefault(s => s.Name == k) ?? (ImgInfo)k)
    ];

    public bool IsEmpty => _imgInfos.Length == 0;

    public IEnumerable<Str> Get(Img img) =>
        img.GetExifProfile() is {} exif
            ? _imgInfos.Select(info => info switch {
                Extractor e => e.GetExif(exif) ?? e.GetAttr(img) ?? PlaceHolder, Str s => s
            })
            : _imgInfos.Select(info => info switch {
                Extractor e => e.GetAttr(img) ?? PlaceHolder, Str s => s
            });

    union ImgInfo(Extractor, Str);
    sealed record Extractor(Str Name, Func<IExifProfile, Str?> GetExif, Func<Img, Str?> GetAttr);
}

file static class Exif {
    extension(IExifProfile exif) {
        public Str? GetExposureTime() =>
            (exif.GetValue(ExposureTime)?.Value.ToDouble())?.FmtExposureTime();

        public Str? GetFocalLength() =>
            (exif.GetValue(FocalLength)?.Value.ToDouble())?.FmtFocalLength();

        public Str? GetFocalLength35() =>
            ((f64?)exif.GetValue(FocalLengthIn35mmFilm)?.Value)?.FmtFocalLength();

        public Str? GetFNumber() => (exif.GetValue(FNumber)?.Value.ToDouble())?.FmtFNumber();

        public Str? GetIso() =>
            exif.GetValue(ISOSpeedRatings)?.Value is [var v, ..]
                ? Fmt.FmtIso(v)
                : null;

        public Str? GetDateTime() => exif.GetValue(DateTimeOriginal)?.Value.FmtDateTime();
        public Str? GetArtist() => exif.GetValue(Artist)?.Value;
        public Str? GetCopyright() => exif.GetValue(Copyright)?.Value;
        public Str? GetBodyModel() => exif.GetValue(Model)?.Value;
        public Str? GetBodyMake() => exif.GetValue(Make)?.Value;
        public Str? GetBodySerialNum() => exif.GetValue(SerialNumber)?.Value;
        public Str? GetLensModel() => exif.GetValue(LensModel)?.Value;
        public Str? GetLensMake() => exif.GetValue(LensMake)?.Value;
        public Str? GetLensSerialNum() => exif.GetValue(LensSerialNumber)?.Value;
        public Str? GetSoftware() => exif.GetValue(Software)?.Value;
    }
}

file static class ImgAttr {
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

        public Str? GetIso() {
            var s = img.GetAttribute("exif:ISOSpeedRatings") ?? img.GetAttribute("dng:iso.setting");
            return int.TryParsePartial(s, NumberStyles.Any, InvariantCulture, out var v, out _)
                ? Fmt.FmtIso(v)
                : null;
        }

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
}

file static class Fmt {
    extension(f64 v) {
        public Str FmtExposureTime() =>
            v switch {
                0 => "0 s", > 0 and <= .37 => $"1/{1 / v:0} s", > .37 => $"{v:0.#} s", _ => $"{v}"
            };

        public Str FmtFocalLength() => $"{v:0.##} mm";
        public Str FmtFNumber() => $"f/{v:0.##}";
    }

    public static Str FmtIso(int v) => $"ISO {v:0}";

    public static Str FmtDateTime(this Str s) =>
        s.Length switch {
            19 => $"{s[..4]}-{s[5..7]}-{s[8..]}", 25 => $"{s[..10]} {s[11..19]}", _ => s
        };

    extension(Str? s) {
        public f64? ToExposureTime() =>
            s?.Split('/', 3) switch {
                [var num, var den, ..] => num.ToF64() / den.ToF64() ?? s.ToF64(), _ => s.ToF64()
            };

        public f64? ToF64() =>
            f64.TryParsePartial(s, NumberStyles.Any, InvariantCulture, out var v, out _)
                ? v
                : null;
    }
}
