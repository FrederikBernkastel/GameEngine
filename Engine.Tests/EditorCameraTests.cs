namespace Engine.Tests;

public class EditorCameraTests
{
    // Камера в (0,0,-d), смотрит вдоль +Z, пивот в начале координат.
    private static EditorCamera CameraLookingPlusZ(float distance = 10f)
        => new() { Position = new Vector3(0, 0, -distance), Yaw = 0f, Pitch = 0f, Distance = distance };

    [Fact]
    public void Look_DragRight_TurnsRight()
    {
        var cam = CameraLookingPlusZ();
        float yaw0 = cam.Yaw;
        cam.Look(10, 0);
        Assert.True(cam.Yaw > yaw0);
    }

    [Fact]
    public void Look_DragDown_LooksDown()
    {
        var cam = CameraLookingPlusZ();
        float pitch0 = cam.Pitch;
        cam.Look(0, 10);
        Assert.True(cam.Pitch < pitch0);
    }

    [Fact]
    public void Look_ClampsPitch()
    {
        var cam = CameraLookingPlusZ();
        cam.Look(0, 100000);
        Assert.True(cam.Pitch >= -1.5f - 1e-4f);
        cam.Look(0, -100000);
        Assert.True(cam.Pitch <= 1.5f + 1e-4f);
    }

    [Fact]
    public void Orbit_DragRight_MovesCameraLeft()
    {
        var cam = CameraLookingPlusZ();
        var before = cam.Eye;
        cam.Orbit(10, 0);
        Assert.True(cam.Eye.X < before.X, $"before={before.X}, after={cam.Eye.X}");
    }

    [Fact]
    public void Orbit_DragDown_MovesCameraUp()
    {
        var cam = CameraLookingPlusZ();
        var before = cam.Eye;
        cam.Orbit(0, 10);
        Assert.True(cam.Eye.Y > before.Y, $"before={before.Y}, after={cam.Eye.Y}");
    }

    [Fact]
    public void Pan_DragRight_MovesCameraLeft()
    {
        var cam = CameraLookingPlusZ();
        var before = cam.Eye;
        cam.Pan(10, 0);
        Assert.True(cam.Eye.X < before.X);
    }

    [Fact]
    public void Zoom_WheelForward_MovesAlongForward()
    {
        var cam = CameraLookingPlusZ();
        var before = cam.Eye;
        cam.Zoom(1); // forward = +Z
        Assert.True(cam.Eye.Z > before.Z);
    }

    [Fact]
    public void Move_Forward_AdvancesPosition()
    {
        var cam = CameraLookingPlusZ();
        var before = cam.Position;
        cam.Move(0, 0, 1, speed: 10f, dt: 1f);
        AssertExtensions.Vec3(before + cam.Forward * 10f, cam.Position);
    }

    [Fact]
    public void Focus_SetsTarget_AndClampsDistance()
    {
        var cam = new EditorCamera { Distance = 100 };
        cam.Focus(new Vector3(1, 2, 3));
        AssertExtensions.Vec3(new Vector3(1, 2, 3), cam.Target);
        Assert.InRange(cam.Distance, 2f, 50f);
    }

    [Fact]
    public void GetProjection_MatchesCameraMatrices()
    {
        var cam = new EditorCamera();
        var expected = CameraMatrices.GetProjection(cam.Fov, 1.5f, cam.Near, cam.Far);
        Assert.Equal(expected, cam.GetProjection(1.5f));
    }
}
