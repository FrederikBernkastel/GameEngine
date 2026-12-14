using System.IO;
using System.IO.Compression;

namespace Engine.Rendering;

/// <summary>
/// Загрузчик PNG (8-бит, colorType 0/2/4/6, без интерлейса). Использует <see cref="ZLibStream"/> — без внешних зависимостей.
/// </summary>
public static class PngLoader
{
    private static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };

    public static TextureData? Load(string path)
        => File.Exists(path) ? Parse(File.ReadAllBytes(path)) : null;

    public static TextureData? Parse(byte[] bytes)
    {
        if (bytes == null || bytes.Length < 8)
            return null;
        for (int i = 0; i < 8; i++)
            if (bytes[i] != Signature[i])
                return null;

        int width = 0, height = 0, bitDepth = 0, colorType = 0, interlace = 0;
        using var idat = new MemoryStream();

        int position = 8;
        while (position + 8 <= bytes.Length)
        {
            int length = (int)ReadUInt32Be(bytes, position);
            string type = System.Text.Encoding.ASCII.GetString(bytes, position + 4, 4);
            int dataStart = position + 8;
            if (dataStart + length + 4 > bytes.Length)
                break;

            switch (type)
            {
                case "IHDR":
                    width = (int)ReadUInt32Be(bytes, dataStart);
                    height = (int)ReadUInt32Be(bytes, dataStart + 4);
                    bitDepth = bytes[dataStart + 8];
                    colorType = bytes[dataStart + 9];
                    interlace = bytes[dataStart + 12];
                    break;
                case "IDAT":
                    idat.Write(bytes, dataStart, length);
                    break;
                case "IEND":
                    position = bytes.Length;
                    break;
            }

            position = dataStart + length + 4;
        }

        int channels = colorType switch { 0 => 1, 2 => 3, 4 => 2, 6 => 4, _ => 0 };
        if (width <= 0 || height <= 0 || bitDepth != 8 || interlace != 0 || channels == 0)
            return null;

        idat.Position = 0;
        byte[] raw;
        using (var zlib = new ZLibStream(idat, CompressionMode.Decompress))
        using (var inflated = new MemoryStream())
        {
            zlib.CopyTo(inflated);
            raw = inflated.ToArray();
        }

        int stride = width * channels;
        if (raw.Length < (stride + 1) * height)
            return null;

        var image = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            int filter = raw[y * (stride + 1)];
            int source = y * (stride + 1) + 1;
            int destination = y * stride;
            int previous = (y - 1) * stride;

            for (int i = 0; i < stride; i++)
            {
                byte a = i >= channels ? image[destination + i - channels] : (byte)0;
                byte c = y > 0 ? image[previous + i] : (byte)0;
                byte d = y > 0 && i >= channels ? image[previous + i - channels] : (byte)0;
                byte value = raw[source + i];

                image[destination + i] = filter switch
                {
                    0 => value,
                    1 => (byte)(value + a),
                    2 => (byte)(value + c),
                    3 => (byte)(value + ((a + c) >> 1)),
                    4 => (byte)(value + Paeth(a, c, d)),
                    _ => value
                };
            }
        }

        var pixels = new byte[width * height * 4];
        for (int i = 0; i < width * height; i++)
        {
            byte r, g, b, alpha;
            switch (channels)
            {
                case 1: r = g = b = image[i]; alpha = 255; break;
                case 2: r = g = b = image[i * 2]; alpha = image[i * 2 + 1]; break;
                case 3: r = image[i * 3]; g = image[i * 3 + 1]; b = image[i * 3 + 2]; alpha = 255; break;
                default: r = image[i * 4]; g = image[i * 4 + 1]; b = image[i * 4 + 2]; alpha = image[i * 4 + 3]; break;
            }

            pixels[i * 4] = r;
            pixels[i * 4 + 1] = g;
            pixels[i * 4 + 2] = b;
            pixels[i * 4 + 3] = alpha;
        }

        return new TextureData(width, height, pixels);
    }

    private static byte Paeth(byte a, byte b, byte c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static uint ReadUInt32Be(byte[] bytes, int offset)
        => (uint)((bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3]);
}
