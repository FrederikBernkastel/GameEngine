namespace Engine.Tests;

public class ShadowMatricesTests
{
    [Fact]
    public void GetOrthographic_MapsDepthToUnitRange()
    {
        var proj = CameraMatrices.GetOrthographic(10f, 10f, 1f, 11f);

        var near = Vector4.Transform(new Vector4(0, 0, 1f, 1f), proj);
        var far = Vector4.Transform(new Vector4(0, 0, 11f, 1f), proj);

        Assert.Equal(0f, near.Z / near.W, 3);
        Assert.Equal(1f, far.Z / far.W, 3);
    }

    [Fact]
    public void ComputeLightViewProjection_CenterIsInsideFrustum()
    {
        var matrix = ShadowMatrices.ComputeLightViewProjection(Vector3.Zero, 5f, new Vector3(0.4f, -1f, 0.3f));

        var clip = Vector4.Transform(new Vector4(0, 0, 0, 1f), matrix);
        var ndc = new Vector3(clip.X / clip.W, clip.Y / clip.W, clip.Z / clip.W);

        Assert.InRange(ndc.X, -1.01f, 1.01f);
        Assert.InRange(ndc.Y, -1.01f, 1.01f);
        Assert.InRange(ndc.Z, 0f, 1.01f);
    }
}
