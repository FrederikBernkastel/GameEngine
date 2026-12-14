using System.IO;

namespace Engine.Rendering;

/// <summary>Загрузчик TGA (несжатый true-color / RLE, 24/32-бит). Без зависимостей.</summary>
public static class TgaLoader
{
    public static TextureData? Load(string path)
        => File.Exists(path) ? Parse(File.ReadAllBytes(path)) : null;

    public static TextureData? Parse(byte[] bytes)
    {
        if (bytes == null || bytes.Length < 18)
            return null;

        int idLength = bytes[0];
        int colorMapType = bytes[1];
        int imageType = bytes[2];
        int width = bytes[12] | (bytes[13] << 8);
        int height = bytes[14] | (bytes[15] << 8);
        int bpp = bytes[16];
        int descriptor = bytes[17];

        bool rle = imageType == 10;
        bool uncompressed = imageType == 2;
        if (colorMapType != 0 || width <= 0 || height <= 0 || (bpp != 24 && bpp != 32) || (!rle && !uncompressed))
            return null;

        int bytesPerPixel = bpp / 8;
        int pixelCount = width * height;
        int offset = 18 + idLength;

        var raw = new byte[pixelCount * bytesPerPixel];
        if (rle)
        {
            int p = offset;
            int i = 0;
            while (i < pixelCount)
            {
                if (p >= bytes.Length)
                    return null;

                int packet = bytes[p++];
                int runLength = (packet & 0x7F) + 1;

                if ((packet & 0x80) != 0)
                {
                    if (p + bytesPerPixel > bytes.Length)
                        return null;
                    for (int j = 0; j < runLength && i < pixelCount; j++)
                    {
                        Array.Copy(bytes, p, raw, i * bytesPerPixel, bytesPerPixel);
                        i++;
                    }
                    p += bytesPerPixel;
                }
                else
                {
                    int count = runLength * bytesPerPixel;
                    if (p + count > bytes.Length)
                        return null;
                    Array.Copy(bytes, p, raw, i * bytesPerPixel, count);
                    i += runLength;
                    p += count;
                }
            }
        }
        else
        {
            int needed = pixelCount * bytesPerPixel;
            if (offset + needed > bytes.Length)
                return null;
            Array.Copy(bytes, offset, raw, 0, needed);
        }

        bool topOrigin = (descriptor & 0x20) != 0;
        var pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            int sourceRow = topOrigin ? y : height - 1 - y;
            for (int x = 0; x < width; x++)
            {
                int s = (sourceRow * width + x) * bytesPerPixel;
                int d = (y * width + x) * 4;
                pixels[d] = raw[s + 2];
                pixels[d + 1] = raw[s + 1];
                pixels[d + 2] = raw[s];
                pixels[d + 3] = bytesPerPixel == 4 ? raw[s + 3] : (byte)255;
            }
        }

        return new TextureData(width, height, pixels);
    }
}
