namespace Engine.Tests;

public class BoundsTests
{
    [Fact]
    public void FromVertices_ComputesMinMax()
    {
        var vertices = new[]
        {
            new Vertex(new Vector3(-1, -2, -3), Vector3.UnitY, Vector2.Zero, Vector3.One),
            new Vertex(new Vector3(4, 5, 6), Vector3.UnitY, Vector2.Zero, Vector3.One)
        };

        var bounds = Bounds.FromVertices(vertices);

        AssertExtensions.Vec3(new Vector3(-1, -2, -3), bounds.Min);
        AssertExtensions.Vec3(new Vector3(4, 5, 6), bounds.Max);
    }

    [Fact]
    public void IntersectsRay_StraightHit_ReturnsDistance()
    {
        var bounds = new Bounds(new Vector3(-1, -1, -1), new Vector3(1, 1, 1));

        bool hit = bounds.IntersectsRay(new Vector3(0, 0, -5), Vector3.UnitZ, out float distance);

        Assert.True(hit);
        Assert.Equal(4f, distance, 4);
    }

    [Fact]
    public void IntersectsRay_Miss_ReturnsFalse()
    {
        var bounds = new Bounds(new Vector3(-1, -1, -1), new Vector3(1, 1, 1));
        Assert.False(bounds.IntersectsRay(new Vector3(5, 0, -5), Vector3.UnitZ, out _));
    }

    [Fact]
    public void IntersectsRay_ParallelOutside_ReturnsFalse()
    {
        var bounds = new Bounds(new Vector3(-1, -1, -1), new Vector3(1, 1, 1));
        Assert.False(bounds.IntersectsRay(new Vector3(0, 5, -5), Vector3.UnitZ, out _));
    }

    [Fact]
    public void MeshBounds_MatchesCubeExtents()
    {
        var cube = MeshPrimitives.Cube();
        AssertExtensions.Vec3(new Vector3(-1, -1, -1), cube.MeshBounds.Min);
        AssertExtensions.Vec3(new Vector3(1, 1, 1), cube.MeshBounds.Max);
    }

    [Fact]
    public void Transform_ScalesBounds()
    {
        var bounds = new Bounds(new Vector3(-1, -1, -1), new Vector3(1, 1, 1));
        var scaled = bounds.Transform(Matrix4x4.CreateScale(2f));

        AssertExtensions.Vec3(new Vector3(-2, -2, -2), scaled.Min);
        AssertExtensions.Vec3(new Vector3(2, 2, 2), scaled.Max);
    }

    [Fact]
    public void Union_CombinesTwoBounds()
    {
        var a = new Bounds(Vector3.Zero, new Vector3(1, 1, 1));
        var b = new Bounds(new Vector3(2, 2, 2), new Vector3(3, 3, 3));

        var union = Bounds.Union(a, b);

        AssertExtensions.Vec3(Vector3.Zero, union.Min);
        AssertExtensions.Vec3(new Vector3(3, 3, 3), union.Max);
    }
}
