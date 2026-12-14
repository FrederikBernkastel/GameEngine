namespace Engine.Tests;

public class FrustumTests
{
    private static Matrix4x4 ViewProj()
    {
        var view = CameraMatrices.GetView(new Vector3(0, 0, -10), Vector3.Zero, Vector3.UnitY);
        var proj = CameraMatrices.GetProjection(MathF.PI / 4f, 1f, 0.1f, 100f);
        return view * proj;
    }

    [Fact]
    public void Intersects_BoxInFront_IsVisible()
    {
        var frustum = Frustum.FromViewProjection(ViewProj());
        Assert.True(frustum.Intersects(new Bounds(new Vector3(-1, -1, -1), new Vector3(1, 1, 1))));
    }

    [Fact]
    public void Intersects_BoxBehindCamera_IsCulled()
    {
        var frustum = Frustum.FromViewProjection(ViewProj());
        Assert.False(frustum.Intersects(new Bounds(new Vector3(-1, -1, -51), new Vector3(1, 1, -49))));
    }

    [Fact]
    public void Intersects_BoxBeyondFarPlane_IsCulled()
    {
        var frustum = Frustum.FromViewProjection(ViewProj());
        Assert.False(frustum.Intersects(new Bounds(new Vector3(-1, -1, 150), new Vector3(1, 1, 152))));
    }

    [Fact]
    public void Intersects_BoxFarToTheSide_IsCulled()
    {
        var frustum = Frustum.FromViewProjection(ViewProj());
        Assert.False(frustum.Intersects(new Bounds(new Vector3(50, -1, -1), new Vector3(52, 1, 1))));
    }
}
