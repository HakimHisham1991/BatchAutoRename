namespace BatchAutoRename;

public readonly record struct ExifDates(DateTime? Original, DateTime? Digitized, DateTime? Modified);

public readonly record struct Id3Info(string? Title, string? Artist, string? Album, string? Track, string? Year);

public static class MediaTags
{
    public static ExifDates ReadExifDates(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length < 4)
            {
                return default;
            }

            var start = new byte[2];
            if (stream.Read(start, 0, 2) != 2 || start[0] != 0xFF || start[1] != 0xD8)
            {
                return default;
            }

            while (stream.Position + 4 < stream.Length)
            {
                var markerStart = stream.ReadByte();
                if (markerStart != 0xFF)
                {
                    break;
                }

                int marker;
                do
                {
                    marker = stream.ReadByte();
                }
                while (marker == 0xFF);

                if (marker < 0 || marker == 0xD9 || marker == 0xDA)
                {
                    break;
                }

                var size = ReadU16(stream);
                if (size < 2)
                {
                    break;
                }

                var payload = size - 2;
                if (marker == 0xE1)
                {
                    var data = new byte[payload];
                    if (stream.Read(data, 0, data.Length) != data.Length)
                    {
                        break;
                    }

                    return ParseExif(data);
                }

                stream.Position += payload;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return default;
        }

        return default;
    }

    public static Id3Info ReadId3(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var v2 = ReadId3v2(stream);
            if (v2.Title is not null || v2.Artist is not null || v2.Album is not null || v2.Track is not null || v2.Year is not null)
            {
                return v2;
            }

            return ReadId3v1(stream);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return default;
        }
    }

    private static ExifDates ParseExif(byte[] data)
    {
        if (data.Length < 14 || data[0] != (byte)'E' || data[1] != (byte)'x' || data[2] != (byte)'i' || data[3] != (byte)'f')
        {
            return default;
        }

        var tiff = 6;
        if (tiff + 8 > data.Length)
        {
            return default;
        }

        var little = data[tiff] == (byte)'I' && data[tiff + 1] == (byte)'I';
        var big = data[tiff] == (byte)'M' && data[tiff + 1] == (byte)'M';
        if (!little && !big)
        {
            return default;
        }

        DateTime? original = null;
        DateTime? digitized = null;
        DateTime? modified = null;
        var ifd = tiff + Read32(data, tiff + 4, little);
        ReadIfd(data, tiff, ifd, little, ref original, ref digitized, ref modified, followExifPointer: true);
        return new ExifDates(original, digitized, modified);
    }

    private static void ReadIfd(
        byte[] data,
        int tiff,
        int ifd,
        bool little,
        ref DateTime? original,
        ref DateTime? digitized,
        ref DateTime? modified,
        bool followExifPointer)
    {
        if (ifd < 0 || ifd + 2 > data.Length)
        {
            return;
        }

        var count = Read16(data, ifd, little);
        var cursor = ifd + 2;
        int? exifPointer = null;
        for (var i = 0; i < count; i++)
        {
            if (cursor + 12 > data.Length)
            {
                return;
            }

            var tag = Read16(data, cursor, little);
            var type = Read16(data, cursor + 2, little);
            var components = Read32(data, cursor + 4, little);
            var value = ReadValue(data, tiff, cursor + 8, little, type, components);
            if (tag == 0x0132)
            {
                modified = ParseExifDate(value);
            }
            else if (tag == 0x9003)
            {
                original = ParseExifDate(value);
            }
            else if (tag == 0x9004)
            {
                digitized = ParseExifDate(value);
            }
            else if (followExifPointer && tag == 0x8769 && components == 1)
            {
                exifPointer = Read32(data, cursor + 8, little);
            }

            cursor += 12;
        }

        if (exifPointer is int pointer)
        {
            ReadIfd(data, tiff, tiff + pointer, little, ref original, ref digitized, ref modified, followExifPointer: false);
        }
    }

    private static string? ReadValue(byte[] data, int tiff, int valueOffset, bool little, int type, int components)
    {
        if (type != 2 || components <= 0)
        {
            return null;
        }

        var size = components;
        var start = size <= 4 ? valueOffset : tiff + Read32(data, valueOffset, little);
        if (start < 0 || start + size > data.Length)
        {
            return null;
        }

        var length = size;
        if (data[start + length - 1] == 0)
        {
            length--;
        }

        return Encoding.ASCII.GetString(data, start, Math.Max(0, length));
    }

    public static DateTime? ParseExifDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var formats = new[] { "yyyy:MM:dd HH:mm:ss", "yyyy:MM:dd" };
        if (DateTime.TryParseExact(text.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static Id3Info ReadId3v2(FileStream stream)
    {
        stream.Position = 0;
        var header = new byte[10];
        if (stream.Read(header, 0, 10) != 10 || header[0] != (byte)'I' || header[1] != (byte)'D' || header[2] != (byte)'3')
        {
            return default;
        }

        var version = header[3];
        var size = Synchsafe(header, 6);
        var tag = new byte[Math.Min(size, (int)Math.Max(0, stream.Length - 10))];
        if (stream.Read(tag, 0, tag.Length) != tag.Length)
        {
            return default;
        }

        string? title = null;
        string? artist = null;
        string? album = null;
        string? track = null;
        string? year = null;
        var frameSizeLength = version == 2 ? 3 : 4;
        var headerLength = version == 2 ? 6 : 10;
        var cursor = 0;
        while (cursor + headerLength < tag.Length)
        {
            if (tag[cursor] == 0)
            {
                break;
            }

            var id = Encoding.ASCII.GetString(tag, cursor, version == 2 ? 3 : 4);
            var frameSize = version == 4
                ? Synchsafe(tag, cursor + 4)
                : ReadBe(tag, cursor + (version == 2 ? 3 : 4), frameSizeLength);
            cursor += headerLength;
            if (frameSize <= 0 || cursor + frameSize > tag.Length)
            {
                break;
            }

            var text = DecodeTextFrame(tag, cursor, frameSize);
            Assign(id, text, ref title, ref artist, ref album, ref track, ref year);
            cursor += frameSize;
        }

        return new Id3Info(Clean(title), Clean(artist), Clean(album), Clean(track), Clean(year));
    }

    private static void Assign(string id, string? text, ref string? title, ref string? artist, ref string? album, ref string? track, ref string? year)
    {
        switch (id)
        {
            case "TIT2":
            case "TT2":
                title = text;
                break;
            case "TPE1":
            case "TP1":
                artist = text;
                break;
            case "TALB":
            case "TAL":
                album = text;
                break;
            case "TRCK":
            case "TRK":
                track = text;
                break;
            case "TYER":
            case "TDRC":
            case "TYE":
                year = text;
                break;
        }
    }

    private static string? DecodeTextFrame(byte[] data, int offset, int size)
    {
        if (size <= 1 || offset + size > data.Length)
        {
            return null;
        }

        var encoding = data[offset];
        var start = offset + 1;
        var length = size - 1;
        try
        {
            return encoding switch
            {
                0 => Encoding.Latin1.GetString(data, start, length),
                1 => Encoding.Unicode.GetString(data, start, length),
                2 => Encoding.BigEndianUnicode.GetString(data, start, length),
                3 => Encoding.UTF8.GetString(data, start, length),
                _ => null,
            };
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static Id3Info ReadId3v1(FileStream stream)
    {
        if (stream.Length < 128)
        {
            return default;
        }

        stream.Position = stream.Length - 128;
        var tag = new byte[128];
        if (stream.Read(tag, 0, 128) != 128 || tag[0] != (byte)'T' || tag[1] != (byte)'A' || tag[2] != (byte)'G')
        {
            return default;
        }

        var title = Clean(Encoding.Latin1.GetString(tag, 3, 30));
        var artist = Clean(Encoding.Latin1.GetString(tag, 33, 30));
        var album = Clean(Encoding.Latin1.GetString(tag, 63, 30));
        var year = Clean(Encoding.Latin1.GetString(tag, 93, 4));
        string? track = null;
        if (tag[125] == 0 && tag[126] != 0)
        {
            track = tag[126].ToString(CultureInfo.InvariantCulture);
        }

        return new Id3Info(title, artist, album, track, year);
    }

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim('\0', ' ').Trim();
    }

    private static int ReadU16(Stream stream)
    {
        var hi = stream.ReadByte();
        var lo = stream.ReadByte();
        if (hi < 0 || lo < 0)
        {
            return 0;
        }

        return (hi << 8) | lo;
    }

    private static int Read16(byte[] data, int offset, bool little)
    {
        if (offset + 2 > data.Length)
        {
            return 0;
        }

        return little ? data[offset] | (data[offset + 1] << 8) : (data[offset] << 8) | data[offset + 1];
    }

    private static int Read32(byte[] data, int offset, bool little)
    {
        if (offset + 4 > data.Length)
        {
            return 0;
        }

        return little
            ? data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24)
            : (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
    }

    private static int ReadBe(byte[] data, int offset, int length)
    {
        var value = 0;
        for (var i = 0; i < length; i++)
        {
            value = (value << 8) | data[offset + i];
        }

        return value;
    }

    private static int Synchsafe(byte[] data, int offset)
    {
        return ((data[offset] & 0x7F) << 21)
            | ((data[offset + 1] & 0x7F) << 14)
            | ((data[offset + 2] & 0x7F) << 7)
            | (data[offset + 3] & 0x7F);
    }
}
