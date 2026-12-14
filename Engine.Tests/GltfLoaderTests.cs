using System.Text;

namespace Engine.Tests;

public class GltfLoaderTests
{
    [Fact]
    public void Parse_TriangleWithoutIndices()
    {
        var json = BuildTriangleGltf();

        var mesh = GltfLoader.Parse(json);

        Assert.NotNull(mesh);
        Assert.Equal(3, mesh!.Vertices.Length);
        Assert.Equal(3, mesh.Indices.Length);
        AssertExtensions.Vec3(new Vector3(1, 0, 0), mesh.Vertices[1].Position);
    }

    [Fact]
    public void Parse_Invalid_ReturnsNull()
        => Assert.Null(GltfLoader.Parse("{ \"asset\": {} }"));

    private static string BuildTriangleGltf()
    {
        var positions = new float[] { 0, 0, 0, 1, 0, 0, 0, 1, 0 };
        var bytes = new byte[positions.Length * 4];
        Buffer.BlockCopy(positions, 0, bytes, 0, bytes.Length);
        string dataUri = "data:application/octet-stream;base64," + Convert.ToBase64String(bytes);

        var json = new StringBuilder();
        json.Append("{ \"asset\": { \"version\": \"2.0\" },");
        json.Append("\"buffers\": [ { \"byteLength\": ").Append(bytes.Length).Append(", \"uri\": \"").Append(dataUri).Append("\" } ],");
        json.Append("\"bufferViews\": [ { \"buffer\": 0, \"byteOffset\": 0, \"byteLength\": ").Append(bytes.Length).Append(" } ],");
        json.Append("\"accessors\": [ { \"bufferView\": 0, \"componentType\": 5126, \"count\": 3, \"type\": \"VEC3\" } ],");
        json.Append("\"meshes\": [ { \"primitives\": [ { \"attributes\": { \"POSITION\": 0 } } ] } ] }");
        return json.ToString();
    }
}
