namespace Engine.Tests;

public class MeshPrimitivesTests
{
    [Fact]
    public void Cube_Has24Vertices_36Indices()
    {
        var m = MeshPrimitives.Cube();
        Assert.Equal(24, m.Vertices.Length);
        Assert.Equal(36, m.Indices.Length);
        AssertIndicesInRange(m);
    }

    [Fact]
    public void Sphere_VertexCount_AndAllOnRadius()
    {
        const int stacks = 8, slices = 12;
        var m = MeshPrimitives.Sphere(2f, stacks, slices);

        Assert.Equal((stacks + 1) * (slices + 1), m.Vertices.Length);
        AssertIndicesInRange(m);
        foreach (var v in m.Vertices)
            Assert.Equal(2f, v.Position.Length(), 4);
    }

    [Fact]
    public void Plane_FlatInXZ_NormalUp()
    {
        var m = MeshPrimitives.Plane(2, 3, 10f, 6f);

        Assert.Equal((2 + 1) * (3 + 1), m.Vertices.Length);
        AssertIndicesInRange(m);
        foreach (var v in m.Vertices)
        {
            Assert.Equal(0f, v.Position.Y, 5);
            Assert.Equal(Vector3.UnitY, v.Normal);
        }
    }

    [Fact]
    public void Cylinder_VertexCount_AndValidIndices()
    {
        const int segments = 12;
        var m = MeshPrimitives.Cylinder(1f, 2f, segments);

        Assert.Equal((segments + 1) * 2 + 2 * (segments + 2), m.Vertices.Length);
        AssertIndicesInRange(m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Sphere_ClampsDegenerateStacks(int badStacks)
    {
        var m = MeshPrimitives.Sphere(1f, badStacks, 3);
        Assert.Equal((2 + 1) * (3 + 1), m.Vertices.Length); // stacks клампится к 2
        AssertIndicesInRange(m);
    }

    [Fact]
    public void Plane_ClampsSegments_ToOneCell()
    {
        var m = MeshPrimitives.Plane(0, 0);
        Assert.Equal(4, m.Vertices.Length); // 1x1 → (1+1)*(1+1)
        AssertIndicesInRange(m);
    }

    [Fact]
    public void Grid_HasExpectedLineVertices_AndValidIndices()
    {
        const int halfLines = 5;
        var m = MeshPrimitives.Grid(halfLines, 1f);

        int lines = (halfLines * 2 + 1) * 2; // вдоль X + вдоль Z
        Assert.Equal(lines * 2, m.Vertices.Length);
        Assert.Equal(lines * 2, m.Indices.Length);
        AssertIndicesInRange(m);
    }

    private static void AssertIndicesInRange(MeshData m)
    {
        foreach (var index in m.Indices)
            Assert.True(index < m.Vertices.Length, $"index {index} out of range (count {m.Vertices.Length})");
    }
}
