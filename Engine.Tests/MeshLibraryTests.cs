namespace Engine.Tests;

public class MeshLibraryTests
{
    [Theory]
    [InlineData("cube")]
    [InlineData("sphere")]
    [InlineData("plane")]
    [InlineData("cylinder")]
    public void Get_KnownMesh_ReturnsData(string id)
    {
        Assert.NotNull(MeshLibrary.Get(id));
    }

    [Fact]
    public void Get_Unknown_ReturnsNull()
    {
        Assert.Null(MeshLibrary.Get("unknown"));
        Assert.Null(MeshLibrary.Get(""));
        Assert.Null(MeshLibrary.Get(null!));
    }

    [Fact]
    public void Contains_ReflectsRegistry()
    {
        Assert.True(MeshLibrary.Contains("cube"));
        Assert.False(MeshLibrary.Contains("nope"));
    }

    [Fact]
    public void Register_AddsImportedMesh()
    {
        var mesh = MeshPrimitives.Cube();
        MeshLibrary.Register("test-import", mesh);

        Assert.True(MeshLibrary.Contains("test-import"));
        Assert.Same(mesh, MeshLibrary.Get("test-import"));
        Assert.Throws<ArgumentException>(() => MeshLibrary.Register("", mesh));
    }

    [Fact]
    public void DefaultScene_MeshIds_AreResolvable()
    {
        var scene = new Scene();
        foreach (var go in scene.GameObjects)
        {
            var mr = go.GetComponent<MeshRendererComponent>();
            if (mr == null)
                continue;
            Assert.True(MeshLibrary.Contains(mr.MeshId), $"MeshId '{mr.MeshId}' отсутствует в MeshLibrary");
        }
    }
}
