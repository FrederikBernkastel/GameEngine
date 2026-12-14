namespace Engine.Tests;

public class TextureFactoryTests
{
    [Fact]
    public void Solid_FillsAllPixels()
    {
        var texture = TextureFactory.Solid(4, new Vector4(0.5f, 1f, 0f, 1f));

        Assert.Equal(4, texture.Width);
        Assert.Equal(4, texture.Height);
        Assert.Equal(4 * 4 * 4, texture.Pixels.Length);
        Assert.Equal(1f, texture.GetPixel(0, 0).Y, 2);
        Assert.Equal(0f, texture.GetPixel(3, 3).Z, 2);
    }

    [Fact]
    public void Checkerboard_AlternatesCells()
    {
        var texture = TextureFactory.Checkerboard(64, 8); // ячейка 8px

        var a00 = texture.GetPixel(0, 0);
        var a11 = texture.GetPixel(8, 8);
        var b10 = texture.GetPixel(8, 0);

        Assert.Equal(a00, a11);
        Assert.NotEqual(a00, b10);
    }

    [Fact]
    public void Checkerboard_HasExpectedBufferSize()
    {
        var texture = TextureFactory.Checkerboard(32, 4);
        Assert.Equal(32, texture.Width);
        Assert.Equal(32 * 32 * 4, texture.Pixels.Length);
    }

    [Fact]
    public void Solid_ClampsSizeToOne()
    {
        var texture = TextureFactory.Solid(0, Vector4.One);
        Assert.Equal(1, texture.Width);
    }
}
