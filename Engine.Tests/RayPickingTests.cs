namespace Engine.Tests;

public class RayPickingTests
{
    private static (Matrix4x4 viewProj, Vector2 size) Setup()
    {
        var view = CameraMatrices.GetView(new Vector3(0, 0, -10), Vector3.Zero, Vector3.UnitY);
        var proj = CameraMatrices.GetProjection(MathF.PI / 4f, 1f, 0.1f, 100f);
        return (view * proj, new Vector2(640, 480));
    }

    [Fact]
    public void ScreenToRay_Center_PointsAlongForward()
    {
        var (viewProj, size) = Setup();

        bool ok = RayPicking.ScreenToRay(new Vector2(size.X / 2, size.Y / 2), size, viewProj, out _, out var dir);

        Assert.True(ok);
        Assert.Equal(0f, dir.X, 3);
        Assert.Equal(0f, dir.Y, 3);
        Assert.Equal(1f, dir.Z, 3);
    }

    [Fact]
    public void Pick_ReturnsNearestObject()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();

        var near = scene.CreateGameObject("Near");
        near.AddComponent<MeshRendererComponent>().MeshId = "cube"; // в начале координат

        var far = scene.CreateGameObject("Far");
        far.Transform.Position = new Vector3(0, 0, 20);
        far.AddComponent<MeshRendererComponent>().MeshId = "cube";

        var (viewProj, size) = Setup();

        var picked = RayPicking.Pick(scene, viewProj, new Vector2(size.X / 2, size.Y / 2), size);

        Assert.Same(near, picked);
    }

    [Fact]
    public void Pick_Corner_Misses()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        var cube = scene.CreateGameObject("Cube");
        cube.AddComponent<MeshRendererComponent>().MeshId = "cube";

        var (viewProj, size) = Setup();

        var picked = RayPicking.Pick(scene, viewProj, new Vector2(1, 1), size);

        Assert.Null(picked);
    }

    [Fact]
    public void WorldToScreen_StandardOrientation()
    {
        var view = CameraMatrices.GetView(new Vector3(0, 0, -10), Vector3.Zero, Vector3.UnitY);
        var proj = CameraMatrices.GetProjection(MathF.PI / 4f, 1f, 0.1f, 100f);
        var viewProj = view * proj;
        var rectMin = Vector2.Zero;
        var size = new Vector2(800, 600);

        Assert.True(RayPicking.WorldToScreen(Vector3.Zero, viewProj, rectMin, size, out var center));
        Assert.True(RayPicking.WorldToScreen(new Vector3(1, 0, 0), viewProj, rectMin, size, out var right));
        Assert.True(RayPicking.WorldToScreen(new Vector3(0, 1, 0), viewProj, rectMin, size, out var up));

        // Мировая точка-цель -> центр вьюпорта
        Assert.Equal(size.X / 2f, center.X, 2);
        Assert.Equal(size.Y / 2f, center.Y, 2);
        // +X -> вправо, +Y -> ВВЕРХ (экранная Y уменьшается)
        Assert.True(right.X > center.X);
        Assert.True(up.Y < center.Y);
    }

    [Fact]
    public void WorldToScreen_And_ScreenToRay_AreInverse()
    {
        var view = CameraMatrices.GetView(new Vector3(0, 0, -10), Vector3.Zero, Vector3.UnitY);
        var proj = CameraMatrices.GetProjection(MathF.PI / 4f, 1f, 0.1f, 100f);
        var viewProj = view * proj;
        var size = new Vector2(800, 600);

        Assert.True(RayPicking.WorldToScreen(new Vector3(0, 1, 0), viewProj, Vector2.Zero, size, out var screen));
        Assert.True(RayPicking.ScreenToRay(screen, size, viewProj, out var origin, out var dir));

        // Луч, построенный по экранной точке, должен проходить близко к исходной мировой точке.
        var toPoint = new Vector3(0, 1, 0) - origin;
        var t = Vector3.Dot(toPoint, dir);
        var closest = origin + dir * t;
        AssertExtensions.Vec3(new Vector3(0, 1, 0), closest, 2);
    }

    [Fact]
    public void Pick_IgnoresObjectsWithoutMeshRenderer()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        scene.CreateGameObject("Empty"); // без MeshRenderer

        var (viewProj, size) = Setup();

        Assert.Null(RayPicking.Pick(scene, viewProj, new Vector2(size.X / 2, size.Y / 2), size));
    }
}
