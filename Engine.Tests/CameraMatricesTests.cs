namespace Engine.Tests;

public class CameraMatricesTests
{
    [Fact]
    public void GetProjection_AspectOne_EqualXyScale()
    {
        var proj = CameraMatrices.GetProjection(MathF.PI / 4f, 1f, 0.1f, 100f);
        Assert.Equal(proj.M11, proj.M22, 5);
    }

    [Fact]
    public void GetProjection_WideAspect_ReducesXScale()
    {
        var square = CameraMatrices.GetProjection(1f, 1f, 0.1f, 100f);
        var wide = CameraMatrices.GetProjection(1f, 2f, 0.1f, 100f);
        Assert.Equal(square.M11 / 2f, wide.M11, 5);
    }

    [Fact]
    public void GetView_LooksAlongForward()
    {
        var view = CameraMatrices.GetView(new Vector3(0, 0, -4), Vector3.Zero, Vector3.UnitY);
        var inView = Vector3.Transform(Vector3.Zero, view);

        Assert.Equal(0f, inView.X, 4);
        Assert.Equal(0f, inView.Y, 4);
        Assert.Equal(4f, inView.Z, 4);
    }

    [Fact]
    public void GetView_DegenerateUp_DoesNotProduceNaN()
    {
        // forward параллелен up — раньше давало NaN
        var view = CameraMatrices.GetView(Vector3.Zero, new Vector3(0, 1, 0), Vector3.UnitY);
        Assert.False(float.IsNaN(view.M11));
        Assert.False(float.IsNaN(view.M22));
        Assert.False(float.IsNaN(view.M33));
    }

    [Fact]
    public void GetView_ZeroDirection_DoesNotProduceNaN()
    {
        var view = CameraMatrices.GetView(Vector3.Zero, Vector3.Zero, Vector3.UnitY);
        Assert.False(float.IsNaN(view.M11));
    }
}
