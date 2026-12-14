namespace Engine.Tests;

public class CameraComponentTests
{
    [Fact]
    public void GetView_DistanceAlongForward()
    {
        var go = new GameObject("cam");
        go.Transform.Position = new Vector3(0, 0, -4);
        var cam = go.AddComponent<CameraComponent>();

        var inView = Vector3.Transform(Vector3.Zero, cam.GetView());

        Assert.Equal(0f, inView.X, 4);
        Assert.Equal(0f, inView.Y, 4);
        Assert.Equal(4f, inView.Z, 4);
    }

    [Fact]
    public void GetProjection_UsesComponentSettings()
    {
        var go = new GameObject("cam");
        var cam = go.AddComponent<CameraComponent>();
        cam.Fov = 1f;
        cam.Near = 0.5f;
        cam.Far = 50f;

        var expected = CameraMatrices.GetProjection(1f, 1f, 0.5f, 50f);
        Assert.Equal(expected, cam.GetProjection(1f));
    }

    [Fact]
    public void GetProjection_NonPositiveAspect_FallsBackToOne()
    {
        var go = new GameObject("cam");
        var cam = go.AddComponent<CameraComponent>();
        Assert.Equal(cam.GetProjection(1f), cam.GetProjection(0f));
    }

    [Fact]
    public void GetView_PitchNinety_DoesNotProduceNaN()
    {
        var go = new GameObject("cam");
        go.Transform.Rotation = new Vector3(MathF.PI / 2f, 0, 0);
        var cam = go.AddComponent<CameraComponent>();

        var view = cam.GetView();
        Assert.False(float.IsNaN(view.M11));
        Assert.False(float.IsNaN(view.M22));
    }
}
