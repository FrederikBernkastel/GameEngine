namespace Engine.Tests;

public class BmpLoaderTests
{
    [Fact]
    public void Parse_TwoByTwo_ReadsRgbaTopDown()
    {
        // Строки в BMP хранятся снизу-вверх: [низ: red, green], [верх: blue, white].
        var bytes = MakeBmp24(2, 2, new (byte, byte, byte)[]
        {
            (255, 0, 0), (0, 255, 0),
            (0, 0, 255), (255, 255, 255)
        });

        var texture = BmpLoader.Parse(bytes);

        Assert.NotNull(texture);
        Assert.Equal(2, texture!.Width);
        Assert.Equal(2, texture.Height);
        Assert.Equal(1f, texture.GetPixel(0, 0).Z, 2); // верх-лево: синий
        Assert.Equal(1f, texture.GetPixel(0, 1).X, 2); // низ-лево: красный
    }

    [Fact]
    public void Parse_Invalid_ReturnsNull()
    {
        Assert.Null(BmpLoader.Parse(new byte[] { 1, 2, 3 }));
        Assert.Null(BmpLoader.Parse(Array.Empty<byte>()));
    }

    private static byte[] MakeBmp24(int width, int height, (byte r, byte g, byte b)[] bottomUpPixels)
    {
        int rowSize = (width * 3 + 3) / 4 * 4;
        int dataSize = rowSize * height;
        const int offset = 54;
        var bytes = new byte[offset + dataSize];

        bytes[0] = (byte)'B';
        bytes[1] = (byte)'M';
        WriteInt32(bytes, 2, offset + dataSize);
        WriteInt32(bytes, 10, offset);
        WriteInt32(bytes, 14, 40);
        WriteInt32(bytes, 18, width);
        WriteInt32(bytes, 22, height);
        WriteInt16(bytes, 26, 1);
        WriteInt16(bytes, 28, 24);
        WriteInt32(bytes, 30, 0);
        WriteInt32(bytes, 34, dataSize);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var color = bottomUpPixels[y * width + x];
                int s = offset + y * rowSize + x * 3;
                bytes[s] = color.b;
                bytes[s + 1] = color.g;
                bytes[s + 2] = color.r;
            }
        }

        return bytes;
    }

    private static void WriteInt32(byte[] bytes, int offset, int value)
    {
        bytes[offset] = (byte)value;
        bytes[offset + 1] = (byte)(value >> 8);
        bytes[offset + 2] = (byte)(value >> 16);
        bytes[offset + 3] = (byte)(value >> 24);
    }

    private static void WriteInt16(byte[] bytes, int offset, short value)
    {
        bytes[offset] = (byte)value;
        bytes[offset + 1] = (byte)(value >> 8);
    }
}
