using System.IO;
using System.IO.Compression;

namespace Engine.Tests;

public class PngLoaderTests
{
    [Fact]
    public void Parse_TwoByTwoRgba()
    {
        var bytes = MakePng(2, 2, new byte[]
        {
            0, 0, 255, 255, 255, 255, 255, 255,   // верхняя строка: синий, белый
            255, 0, 0, 255, 0, 255, 0, 255        // нижняя строка: красный, зелёный
        });

        var texture = PngLoader.Parse(bytes);

        Assert.NotNull(texture);
        Assert.Equal(2, texture!.Width);
        Assert.Equal(1f, texture.GetPixel(0, 0).Z, 2); // верх-лево: синий
        Assert.Equal(1f, texture.GetPixel(0, 1).X, 2); // низ-лево: красный
    }

    [Fact]
    public void Parse_Invalid_ReturnsNull()
        => Assert.Null(PngLoader.Parse(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));

    private static byte[] MakePng(int width, int height, byte[] rgbaRows)
    {
        int stride = width * 4;
        var raw = new byte[height * (1 + stride)];
        for (int y = 0; y < height; y++)
        {
            raw[y * (1 + stride)] = 0; // filter: None
            Array.Copy(rgbaRows, y * stride, raw, y * (1 + stride) + 1, stride);
        }

        byte[] compressed;
        using (var buffer = new MemoryStream())
        {
            using (var zlib = new ZLibStream(buffer, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(raw, 0, raw.Length);
            compressed = buffer.ToArray();
        }

        using var output = new MemoryStream();
        output.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);

        var ihdr = new byte[13];
        WriteUInt32Be(ihdr, 0, (uint)width);
        WriteUInt32Be(ihdr, 4, (uint)height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // RGBA
        WriteChunk(output, "IHDR", ihdr);
        WriteChunk(output, "IDAT", compressed);
        WriteChunk(output, "IEND", Array.Empty<byte>());
        return output.ToArray();
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        var length = new byte[4];
        WriteUInt32Be(length, 0, (uint)data.Length);
        stream.Write(length, 0, 4);
        stream.Write(System.Text.Encoding.ASCII.GetBytes(type), 0, 4);
        stream.Write(data, 0, data.Length);
        stream.Write(new byte[4], 0, 4); // CRC не проверяется парсером
    }

    private static void WriteUInt32Be(byte[] bytes, int offset, uint value)
    {
        bytes[offset] = (byte)(value >> 24);
        bytes[offset + 1] = (byte)(value >> 16);
        bytes[offset + 2] = (byte)(value >> 8);
        bytes[offset + 3] = (byte)value;
    }
}
