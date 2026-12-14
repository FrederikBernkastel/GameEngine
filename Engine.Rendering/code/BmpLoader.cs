using System.IO;

namespace Engine.Rendering;

/// <summary>
/// Минимальный загрузчик BMP (несжатый 24/32-бит). Без внешних зависимостей.
/// </summary>
public static class BmpLoader
{
    public static TextureData? Load(string path)
        => File.Exists(path) ? Parse(File.ReadAllBytes(path)) : null;

    public static TextureData? Parse(byte[] bytes)
    {
        if (bytes == null || bytes.Length < 54)
            return null;
        if (bytes[0] != (byte)'B' || bytes[1] != (byte)'M')
            return null;

        int dataOffset = ReadInt32(bytes, 10);
        int headerSize = ReadInt32(bytes, 14);
        if (headerSize < 40)
            return null;

        int width = ReadInt32(bytes, 18);
        int height = ReadInt32(bytes, 22);
        int bitCount = ReadInt16(bytes, 28);
        int compression = ReadInt32(bytes, 30);

        if (compression != 0 || width <= 0 || height == 0 || (bitCount != 24 && bitCount != 32))
            return null;

        bool topDown = height < 0;
        int h = Math.Abs(height);
        int bytesPerPixel = bitCount / 8;
        int rowSize = ((width * bitCount + 31) / 32) * 4;

        if (dataOffset + rowSize * h > bytes.Length)
            return null;

        var pixels = new byte[width * h * 4];
        for (int y = 0; y < h; y++)
        {
            int sourceRow = topDown ? y : h - 1 - y;
            int rowStart = dataOffset + sourceRow * rowSize;

            for (int x = 0; x < width; x++)
            {
                int s = rowStart + x * bytesPerPixel;
                int d = (y * width + x) * 4;
                pixels[d] = bytes[s + 2];     // R (BMP хранит BGR)
                pixels[d + 1] = bytes[s + 1]; // G
                pixels[d + 2] = bytes[s];     // B
                pixels[d + 3] = bitCount == 32 ? bytes[s + 3] : (byte)255;
            }
        }

        return new TextureData(width, h, pixels);
    }

    private static int ReadInt32(byte[] bytes, int offset)
        => bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24);

    private static int ReadInt16(byte[] bytes, int offset)
        => bytes[offset] | (bytes[offset + 1] << 8);
}
