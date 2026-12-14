namespace Engine.Tests;

public class TgaLoaderTests
{
    [Fact]
    public void Parse_TwoByTwo_ReadsTopDownRgba()
    {
        // Строки хранятся снизу-вверх: [низ: red, green], [верх: blue, white].
        var bytes = MakeTga24(2, 2, new (byte, byte, byte)[]
        {
            (255, 0, 0), (0, 255, 0),
            (0, 0, 255), (255, 255, 255)
        });

        var texture = TgaLoader.Parse(bytes);

        Assert.NotNull(texture);
        Assert.Equal(2, texture!.Width);
        Assert.Equal(1f, texture.GetPixel(0, 0).Z, 2); // верх-лево: синий
        Assert.Equal(1f, texture.GetPixel(0, 1).X, 2); // низ-лево: красный
    }

    [Fact]
    public void Parse_Invalid_ReturnsNull()
        => Assert.Null(TgaLoader.Parse(new byte[] { 1, 2, 3 }));

    private static byte[] MakeTga24(int width, int height, (byte r, byte g, byte b)[] bottomUpPixels)
    {
        var bytes = new byte[18 + width * height * 3];
        bytes[2] = 2; // uncompressed true-color
        bytes[12] = (byte)width;
        bytes[13] = (byte)(width >> 8);
        bytes[14] = (byte)height;
        bytes[15] = (byte)(height >> 8);
        bytes[16] = 24;
        bytes[17] = 0; // bottom-left origin

        int p = 18;
        for (int i = 0; i < bottomUpPixels.Length; i++)
        {
            var color = bottomUpPixels[i];
            bytes[p++] = color.b;
            bytes[p++] = color.g;
            bytes[p++] = color.r;
        }

        return bytes;
    }
}
