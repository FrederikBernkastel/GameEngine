namespace Engine.Tests;

public class SkyboxFactoryTests
{
    [Fact]
    public void CreateGradient_HasSixFaces()
    {
        var skybox = SkyboxFactory.CreateGradient(8, Vector3.One, Vector3.Zero);

        Assert.Equal(8, skybox.FaceSize);
        Assert.Equal(6, skybox.Faces.Length);
        foreach (var face in skybox.Faces)
            Assert.Equal(8 * 8 * 4, face.Pixels.Length);
    }

    [Fact]
    public void CreateGradient_TopFaceBrighterThanBottom()
    {
        var skybox = SkyboxFactory.CreateGradient(8, new Vector3(1f, 1f, 1f), new Vector3(0f, 0f, 0f));

        var top = skybox.Faces[2].GetPixel(4, 4);    // +Y
        var bottom = skybox.Faces[3].GetPixel(4, 4); // -Y

        Assert.True(top.X > bottom.X);
        Assert.True(top.X > 0.8f);
        Assert.True(bottom.X < 0.2f);
    }

    [Fact]
    public void Register_RequiresId()
    {
        var data = SkyboxFactory.CreateGradient(4, Vector3.One, Vector3.Zero);
        Assert.Throws<ArgumentException>(() => SkyboxLibrary.Register("", data));
    }

    [Fact]
    public void Contains_BuiltinGradient()
    {
        Assert.True(SkyboxLibrary.Contains("gradient"));
        Assert.NotNull(SkyboxLibrary.Get("gradient"));
        Assert.False(SkyboxLibrary.Contains("no-such-sky"));
    }
}
