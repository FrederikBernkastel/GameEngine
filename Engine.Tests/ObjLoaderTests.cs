namespace Engine.Tests;

public class ObjLoaderTests
{
    [Fact]
    public void Parse_Triangle()
    {
        const string obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n";

        var mesh = ObjLoader.Parse(obj);

        Assert.NotNull(mesh);
        Assert.Equal(3, mesh!.Vertices.Length);
        Assert.Equal(3, mesh.Indices.Length);
        AssertExtensions.Vec3(new Vector3(1, 0, 0), mesh.Vertices[1].Position);
    }

    [Fact]
    public void Parse_Quad_IsTriangulated()
    {
        const string obj = "v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nf 1 2 3 4\n";

        var mesh = ObjLoader.Parse(obj);

        Assert.NotNull(mesh);
        Assert.Equal(4, mesh!.Vertices.Length);
        Assert.Equal(6, mesh.Indices.Length); // 2 треугольника
    }

    [Fact]
    public void Parse_WithNormalsAndUvs()
    {
        const string obj =
            "v 0 0 0\nv 1 0 0\nv 0 1 0\n" +
            "vt 0 0\nvt 1 0\nvt 0 1\n" +
            "vn 0 0 1\n" +
            "f 1/1/1 2/2/1 3/3/1\n";

        var mesh = ObjLoader.Parse(obj);

        Assert.NotNull(mesh);
        AssertExtensions.Vec3(new Vector3(0, 0, 1), mesh!.Vertices[0].Normal);
        Assert.Equal(1f, mesh.Vertices[1].TexCoord.X, 4);
    }

    [Fact]
    public void Parse_NegativeIndices_AreRelative()
    {
        const string obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1\n";

        var mesh = ObjLoader.Parse(obj);

        Assert.NotNull(mesh);
        Assert.Equal(3, mesh!.Vertices.Length);
        AssertExtensions.Vec3(new Vector3(0, 0, 0), mesh.Vertices[0].Position);
    }

    [Fact]
    public void Parse_Empty_ReturnsNull()
    {
        Assert.Null(ObjLoader.Parse("# только комментарий\n"));
        Assert.Null(ObjLoader.Parse(""));
    }

    [Fact]
    public void Load_FromFile()
    {
        string path = System.IO.Path.GetTempFileName() + ".obj";
        System.IO.File.WriteAllText(path, "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n");
        try
        {
            var mesh = ObjLoader.Load(path);
            Assert.NotNull(mesh);
            Assert.Equal(3, mesh!.Vertices.Length);
        }
        finally
        {
            System.IO.File.Delete(path);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsNull()
        => Assert.Null(ObjLoader.Load("Z:\\нет_такого_файла.obj"));
}
