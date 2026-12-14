namespace Engine.Tests;

public class TextureLibraryTests
{
    [Theory]
    [InlineData("white")]
    [InlineData("checker")]
    [InlineData("checker-small")]
    public void Get_Known_ReturnsData(string id)
    {
        Assert.NotNull(TextureLibrary.Get(id));
    }

    [Fact]
    public void Get_Unknown_ReturnsNull()
    {
        Assert.Null(TextureLibrary.Get("nope"));
        Assert.Null(TextureLibrary.Get(""));
        Assert.Null(TextureLibrary.Get(null!));
    }

    [Fact]
    public void Contains_ReflectsRegistry()
    {
        Assert.True(TextureLibrary.Contains("checker"));
        Assert.False(TextureLibrary.Contains("nope"));
    }

    [Fact]
    public void Register_AddsImportedTexture()
    {
        var data = TextureFactory.Solid(2, Vector4.One);
        TextureLibrary.Register("test-tex", data);

        Assert.True(TextureLibrary.Contains("test-tex"));
        Assert.Same(data, TextureLibrary.Get("test-tex"));
        Assert.Throws<ArgumentException>(() => TextureLibrary.Register("", data));
    }
}
