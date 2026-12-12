using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AchillesCosmos;

public static class SkinStore
{
    private const int LatestVersion = 7;
    private const int MaxImageBytes = 10 * 1024 * 1024;
    private const int MaxEncodedLength = ((MaxImageBytes + 2) / 3) * 4;
    private const int MaxPackageBytes = 30 * 1024 * 1024;
    private const int MaxPixels = 16 * 1024 * 1024;
    private const int MaxEdge = 16_384;
    private sealed record Package(int Version, Skin Skin);

    // Older readers reject unknown fields. Use the oldest format that preserves the design.
    private static int OutputVersion(Skin skin)
    {
        if (Skin.IsAtmosphere(skin.Pattern)) return 7;
        int version = skin.Pattern switch
        {
            "NightRail" or "Promenade" => 4,
            "Peaks" or "Meadow" or "Nova" => 3,
            "Scale" or "Folio" or "Prism" or "Stars" or "Waves" or "Grid" or "None" => 2,
            _ => throw new InvalidDataException("无法识别皮肤纹理。")
        };
        if (skin.CompanionX != 0 || skin.CompanionY != 0 || skin.CompanionFlip ||
            skin.ArtOpacity != 1 || skin.CompanionOpacity != 1 ||
            skin.SceneSplit.HasValue || skin.SceneAngle.HasValue || skin.SceneFocus.HasValue || skin.MainFocus.HasValue ||
            skin.SceneZoom != 1 || skin.MainZoom != 1)
            return 6;
        if (skin.SceneHorizon.HasValue || skin.RibbonBackground != "" || skin.SplitScene || skin.MainHorizon.HasValue)
            return 5;
        return skin.CompanionImage != "" || skin.CompanionInverted || skin.CompanionSize != Skin.DefaultCompanionSize
            ? 4 : version;
    }

    // Omit optional fields whose design defaults differ from the CLR defaults.
    private static void OmitLayerDefaults(JsonTypeInfo info)
    {
        if (info.Type != typeof(Skin)) return;
        foreach (var property in info.Properties)
        {
            if (property.Name is "companionImage" or "ribbonBackground")
                property.ShouldSerialize = static (_, value) => value is string { Length: > 0 };
            if (property.Name == "companionSize")
                property.ShouldSerialize = static (_, value) => value is not Skin.DefaultCompanionSize;
            if (property.Name is "artOpacity" or "companionOpacity" or "sceneZoom" or "mainZoom")
                property.ShouldSerialize = static (_, value) => value is not 1d;
        }
    }

    // A slider edit copies the record but retains the same image strings.
    private static readonly ConditionalWeakTable<string, BitmapSource> Images = new();
    // Reopening a package creates fresh strings. Share equal images across recent
    // imports without holding on to the base64 data after a skin is discarded.
    private static readonly WeakReference<string>?[] RecentImages = new WeakReference<string>[32];
    private static int nextImage;
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { OmitLayerDefaults } },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 4,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        // Standalone UTF-8 file. Keep Chinese text and '+' in base64 readable.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public static Skin Read(string path)
    {
        try
        {
            Package package;
            using (var file = OpenBounded(path, MaxPackageBytes, "皮肤文件应小于或等于 30 MB。"))
                package = JsonSerializer.Deserialize<Package>(file, Json)
                    ?? throw new InvalidDataException("皮肤文件为空。");
            if (package.Version is < 1 or > LatestVersion)
                throw new InvalidDataException($"暂不支持此版本的皮肤，请使用第 1 至第 {LatestVersion} 版文件。");
            Validate(package.Skin);
            return package.Skin;
        }
        catch (JsonException ex) { throw new InvalidDataException("皮肤文件格式有误，请选择有效的 .cosmos 文件。", ex); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException("无法读取皮肤，请检查文件位置、访问权限和文件占用情况。", ex);
        }
    }

    public static void Write(string path, Skin skin)
    {
        if (skin is null) throw new InvalidDataException("皮肤数据缺失。");
        var snapshot = skin with { };
        Validate(snapshot);
        try
        {
            string target = Path.GetFullPath(path);
            string folder = Path.GetDirectoryName(target) ?? throw new InvalidDataException("请选择文件保存位置。");
            string temporary = Path.Combine(folder, $".{Guid.NewGuid():N}.tmp");
            var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (file)
                {
                    JsonSerializer.Serialize(file, new Package(OutputVersion(snapshot), snapshot), Json);
                    if (file.Length > MaxPackageBytes)
                        throw new InvalidDataException("皮肤过大，请缩小素材后重试。");
                    file.Flush(flushToDisk: true);
                }
                File.Move(temporary, target, overwrite: true);
            }
            catch
            {
                // Cleanup can fail independently (e.g. a scanner opened the file).
                // Preserve the original write or rename error.
                try { File.Delete(temporary); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                throw;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException("无法保存皮肤，请检查存储空间、写入权限和文件占用情况。", ex);
        }
    }

    private static FileStream OpenBounded(string path, int limit, string message)
    {
        var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        try
        {
            long length = file.Length;
            if (length <= 0 || length > limit) throw new InvalidDataException("文件为空或过大。" + message);
            return file;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    public static string LoadImage(string path)
    {
        try
        {
            byte[] data;
            using (var file = OpenBounded(path, MaxImageBytes, "每张图片最多 10 MB。"))
            {
                data = new byte[(int)file.Length];
                file.ReadExactly(data);
            }
            string encoded = Convert.ToBase64String(data);
            CacheImage(encoded, data);
            return encoded;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException("无法读取图片，请检查文件位置、访问权限和文件占用情况。", ex);
        }
    }

    public static BitmapSource? Decode(string encoded)
    {
        if (encoded == "") return null;
        if (encoded is null || encoded.Length > MaxEncodedLength)
            throw new InvalidDataException("图片数据缺失或过大，每张图片最多 10 MB。");
        if (Images.TryGetValue(encoded, out var image)) return image;
        try { return CacheImage(encoded, null); }
        catch (FormatException ex) { throw new InvalidDataException("皮肤内的图片编码有误。", ex); }
    }

    private static BitmapSource CacheImage(string encoded, byte[]? data)
    {
        lock (RecentImages)
        {
            if (Images.TryGetValue(encoded, out var image)) return image;
            foreach (var entry in RecentImages)
            {
                if (entry != null && entry.TryGetTarget(out var key) && key == encoded &&
                    Images.TryGetValue(key, out image)) break;
            }
            image ??= DecodePixels(data ?? Convert.FromBase64String(encoded));
            Images.Add(encoded, image);
            RecentImages[nextImage] = new WeakReference<string>(encoded);
            nextImage = (nextImage + 1) % RecentImages.Length;
            return image;
        }
    }

    private static BitmapSource DecodePixels(byte[] data)
    {
        if (data.Length > MaxImageBytes) throw new InvalidDataException("每张图片最多 10 MB。");
        try
        {
            using var stream = new MemoryStream(data, writable: false);
            const BitmapCreateOptions options = BitmapCreateOptions.IgnoreColorProfile;
            // Inspect the size before loading pixel buffers. No URIs or external images.
            BitmapDecoder decoder;
            if (data.AsSpan().StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]))
            {
                CheckPng(data.AsSpan(8));
                decoder = new PngBitmapDecoder(stream, options, BitmapCacheOption.None);
            }
            else if (data.AsSpan().StartsWith((ReadOnlySpan<byte>)[255, 216, 255]))
            {
                CheckJpeg(data.AsSpan(2));
                decoder = new JpegBitmapDecoder(stream, options, BitmapCacheOption.None);
            }
            else
                throw new InvalidDataException("请选择 PNG 或 JPEG 格式的图片。");

            var frame = decoder.Frames[0];
            CheckDimensions(frame.PixelWidth, frame.PixelHeight);

            var converted = new FormatConvertedBitmap(frame, PixelFormats.Pbgra32, null, 0);
            var frozen = new WriteableBitmap(converted);
            frozen.Freeze();
            return frozen;
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or FormatException
                                   or InvalidOperationException or COMException or IOException or OverflowException)
        {
            throw new InvalidDataException("图片损坏或无法解码，请换一张 PNG 或 JPEG 图片。", ex);
        }
    }

    // Check the PNG chunk boundaries rather than looking for the letters IEND
    // in compressed pixels. WIC can otherwise accept a file missing its tail.
    private static void CheckPng(ReadOnlySpan<byte> chunks)
    {
        if (chunks.Length < 25 || BinaryPrimitives.ReadUInt32BigEndian(chunks) != 13 ||
            !chunks.Slice(4, 4).SequenceEqual("IHDR"u8))
            throw new InvalidDataException("PNG 图片头损坏。");
        CheckDimensions(BinaryPrimitives.ReadUInt32BigEndian(chunks[8..]),
                        BinaryPrimitives.ReadUInt32BigEndian(chunks[12..]));
        while (chunks.Length >= 12)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(chunks);
            if (length > chunks.Length - 12) break;
            if (chunks.Slice(4, 4).SequenceEqual("IEND"u8))
            {
                if (length == 0 && BinaryPrimitives.ReadUInt32BigEndian(chunks[8..]) == 0xAE426082) return;
                break;
            }
            chunks = chunks[(12 + (int)length)..];
        }
        throw new InvalidDataException("PNG 图片不完整，请重新导出图片。");
    }

    private static void CheckDimensions(long width, long height)
    {
        if (width <= 0 || height <= 0 || width > MaxEdge || height > MaxEdge || width * height > MaxPixels)
            throw new InvalidDataException("图片尺寸过大，最多 1677 万像素，单边不超过 16384 像素。");
    }

    // Skip length-prefixed headers (including embedded EXIF thumbnails). WIC
    // may tolerate a cut-off scan. Don't require EOI to be the last file bytes.
    private static void CheckJpeg(ReadOnlySpan<byte> segments)
    {
        while (segments.Length >= 4 && segments[0] == 0xFF)
        {
            byte marker = segments[1];
            if (marker == 0xFF) { segments = segments[1..]; continue; } // fill byte
            int length = BinaryPrimitives.ReadUInt16BigEndian(segments[2..]);
            if (length < 2 || length > segments.Length - 2) break;
            segments = segments[(length + 2)..];
            if (marker == 0xDA) // start of scan
            {
                if (segments.IndexOf((ReadOnlySpan<byte>)[0xFF, 0xD9]) >= 0) return;
                break;
            }
        }
        throw new InvalidDataException("JPEG 图片不完整，请重新导出图片。");
    }

    public static void Validate(Skin skin)
    {
        if (skin is null) throw new InvalidDataException("皮肤数据缺失。");
        CheckText(skin.Name, "皮肤名称", 64);
        CheckText(skin.Caption, "题字", 40, allowEmpty: true);
        CheckText(skin.Credit, "作品署名", 512, allowEmpty: true);
        CheckText(skin.FontFamily, "字体名称", 128);
        if (skin.FontFamily.IndexOfAny([':', '/', '\\', '#', '%', ',', '?', ';']) >= 0)
            throw new InvalidDataException("字体请使用本机字体名称。");
        CheckColor(skin.StartColor);
        CheckColor(skin.EndColor);
        CheckColor(skin.AccentColor);
        CheckColor(skin.TextColor);
        int version = OutputVersion(skin);
        if (skin.Side is not ("Left" or "Right"))
            throw new InvalidDataException("装饰位置只能为左侧或右侧。");
        Range(skin.FontSize, 10, 30, "字号");
        Range(skin.Radius, 0, 32, "圆角");
        Range(skin.Padding, 1, 16, "边距");
        Range(skin.Ribbon, 0, 60, "底栏高度");
        Range(skin.Opacity, .15, 1, "不透明度");
        Range(skin.ArtSize, 0, 180, "装饰尺寸");
        Range(skin.CompanionSize, 0, 180, "副图大小");
        Range(skin.CompanionX, -200, 200, "副图水平位移");
        Range(skin.CompanionY, -100, 100, "副图垂直位移");
        Range(skin.ArtOpacity, 0, 1, "主角色不透明度");
        Range(skin.CompanionOpacity, 0, 1, "第二角色不透明度");
        Range(skin.ArtX, -200, 200, "水平位移");
        Range(skin.ArtY, -100, 100, "垂直位移");
        Range(skin.Rotation, -180, 180, "旋转角度");
        Range(skin.BackgroundOpacity, 0, 1, "背景图不透明度");
        if (skin.SceneHorizon is double horizon) Range(horizon, 0, 1, "取景高度");
        if (skin.MainHorizon is double mainHorizon) Range(mainHorizon, 0, 1, "主图取景高度");
        if (skin.SceneSplit is double split) Range(split, .2, .8, "拼接位置");
        if (skin.SceneAngle is double angle) Range(angle, -45, 45, "拼接角度");
        if (skin.SceneFocus is double focus) Range(focus, 0, 1, "底栏横向取景");
        if (skin.MainFocus is double mainFocus) Range(mainFocus, 0, 1, "主图横向取景");
        Range(skin.SceneZoom, 1, 3, "底栏缩放");
        Range(skin.MainZoom, 1, 3, "主图缩放");
        Range(skin.Speed, 0, 3, "动效速度");
        Range(skin.Detail, 0, 1, "纹理浓度");
        CheckPackageSize(skin, version);
        Decode(skin.Decoration);
        Decode(skin.Background);
        Decode(skin.RibbonBackground);
        Decode(skin.CompanionImage);
    }

    // Validate all pending drafts before the first save. Count the exact size
    // without allocating a second copy of the base64 payloads or decoding them.
    private static void CheckPackageSize(Skin skin, int version)
    {
        long extra = 0;
        string Placeholder(string encoded)
        {
            if (encoded is null || encoded.Length > MaxEncodedLength)
                throw new InvalidDataException("图片数据缺失或过大，每张图片最多 10 MB。");
            if (encoded.Length == 0) return "";
            // The only JSON escapes in legal base64 are optional line breaks and tabs.
            extra += encoded.Length - 1 + encoded.AsSpan().CountAny('\r', '\n', '\t');
            return "x";
        }
        var metadata = skin with
        {
            Decoration = Placeholder(skin.Decoration), Background = Placeholder(skin.Background),
            CompanionImage = Placeholder(skin.CompanionImage), RibbonBackground = Placeholder(skin.RibbonBackground)
        };
        if (extra + JsonSerializer.SerializeToUtf8Bytes(new Package(version, metadata), Json).Length > MaxPackageBytes)
            throw new InvalidDataException("皮肤文件超过 30 MB，请缩小素材后重试。");
    }

    private static void CheckText(string value, string name, int limit, bool allowEmpty = false)
    {
        if (value is null || (!allowEmpty && string.IsNullOrWhiteSpace(value)) || value.Length > limit)
            throw new InvalidDataException($"{name}长度应为 {(allowEmpty ? 0 : 1)} 到 {limit} 个字符。");
        for (int i = 0; i < value.Length;)
        {
            if (!Rune.TryGetRuneAt(value, i, out var c) || Rune.IsControl(c) || c.Value is '\u2028' or '\u2029')
                throw new InvalidDataException($"{name}请使用单行文字。");
            i += c.Utf16SequenceLength;
        }
    }

    private static void CheckColor(string color)
    {
        if (color is not { Length: 7 } || color[0] != '#' ||
            color.AsSpan(1).ContainsAnyExcept("0123456789abcdefABCDEF"))
            throw new InvalidDataException("请使用 #RRGGBB 格式的颜色，例如 #FFD580。");
    }

    private static void Range(double value, double min, double max, string name)
    {
        if (!double.IsFinite(value) || value < min || value > max)
            throw new InvalidDataException($"{name}应在 {min} 到 {max} 之间。");
    }
}
