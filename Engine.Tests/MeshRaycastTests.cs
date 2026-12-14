namespace Engine.Tests;

public class MeshRaycastTests
{
    // Один треугольник в плоскости XZ: (0,0,0), (1,0,0), (0,0,1). AABB = [0,1]x[0,0]x[0,1].
    private static MeshData Triangle()
    {
        var vertices = new[]
        {
            new Vertex(new Vector3(0, 0, 0), Vector3.UnitY, Vector2.Zero, Vector3.One),
            new Vertex(new Vector3(1, 0, 0), Vector3.UnitY, Vector2.Zero, Vector3.One),
            new Vertex(new Vector3(0, 0, 1), Vector3.UnitY, Vector2.Zero, Vector3.One)
        };
        return new MeshData(vertices, new uint[] { 0, 1, 2 });
    }

    [Fact]
    public void Intersect_HitsTriangle()
    {
        bool hit = MeshRaycast.Intersect(Triangle(), new Vector3(0.2f, 1f, 0.2f), new Vector3(0, -1, 0), out float t);

        Assert.True(hit);
        Assert.Equal(1f, t, 4);
    }

    [Fact]
    public void Intersect_InsideAabbButOutsideTriangle_Misses()
    {
        // Точка (0.9, 0, 0.9) внутри AABB [0,1]x[0,1], но вне треугольника (x+z>1).
        // AABB бы дал попадание -> проверяем, что треугольный рейкаст точнее.
        bool hit = MeshRaycast.Intersect(Triangle(), new Vector3(0.9f, 1f, 0.9f), new Vector3(0, -1, 0), out _);

        Assert.False(hit);
    }

    [Fact]
    public void Intersect_Parallel_Misses()
    {
        bool hit = MeshRaycast.Intersect(Triangle(), new Vector3(0.2f, 1f, 0.2f), Vector3.UnitX, out _);
        Assert.False(hit);
    }

    [Fact]
    public void Intersect_Cube_FromFront()
    {
        var cube = MeshPrimitives.Cube();
        bool hit = MeshRaycast.Intersect(cube, new Vector3(0, 0, -5), Vector3.UnitZ, out float t);

        Assert.True(hit);
        Assert.Equal(4f, t, 4);
    }
}
