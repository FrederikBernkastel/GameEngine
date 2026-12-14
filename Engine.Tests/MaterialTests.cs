namespace Engine.Tests;

public class MaterialTests
{
    [Fact]
    public void Default_AlbedoIsWhite()
    {
        Assert.Equal(Vector4.One, new Material().Albedo);
    }

    [Fact]
    public void Albedo_IsSettable()
    {
        var material = new Material { Albedo = new Vector4(0.1f, 0.2f, 0.3f, 1f) };
        Assert.Equal(new Vector4(0.1f, 0.2f, 0.3f, 1f), material.Albedo);
    }
}
