namespace Engine.Tests;

public class GizmoMathTests
{
    [Fact]
    public void DistanceToSegment_ClampsToEndpoints()
    {
        Assert.Equal(0f, GizmoMath.DistanceToSegment(new Vector2(5, 0), Vector2.Zero, new Vector2(10, 0)), 4);
        // точка за концом — расстояние до конца
        Assert.Equal(5f, GizmoMath.DistanceToSegment(new Vector2(15, 0), Vector2.Zero, new Vector2(10, 0)), 4);
        // перпендикуляр
        Assert.Equal(3f, GizmoMath.DistanceToSegment(new Vector2(5, 3), Vector2.Zero, new Vector2(10, 0)), 4);
    }

    [Fact]
    public void AngleAround_MeasuresAngle()
    {
        Assert.Equal(0f, GizmoMath.AngleAround(Vector2.Zero, new Vector2(1, 0)), 4);
        Assert.Equal(MathF.PI / 2f, GizmoMath.AngleAround(Vector2.Zero, new Vector2(0, 1)), 4);
    }

    [Fact]
    public void UnwrapDelta_NormalizesToPiRange()
    {
        Assert.Equal(0.5f, GizmoMath.UnwrapDelta(0.5f + 2f * MathF.PI), 4);
        Assert.Equal(-0.5f, GizmoMath.UnwrapDelta(-0.5f - 2f * MathF.PI), 4);
    }

    [Fact]
    public void GetAxes_World_ReturnsBasis()
    {
        var axes = new Vector3[3];
        GizmoMath.GetAxes(local: false, Vector3.Zero, axes);

        AssertExtensions.Vec3(Vector3.UnitX, axes[0]);
        AssertExtensions.Vec3(Vector3.UnitY, axes[1]);
        AssertExtensions.Vec3(Vector3.UnitZ, axes[2]);
    }

    [Fact]
    public void GetAxes_Local_RotatesBasis()
    {
        var axes = new Vector3[3];
        GizmoMath.GetAxes(local: true, new Vector3(0f, MathF.PI / 2f, 0f), axes); // yaw 90° вокруг Y

        Assert.Equal(0f, axes[0].X, 3);
        Assert.Equal(-1f, axes[0].Z, 3);
    }

    [Fact]
    public void Snap_RoundsToStep()
    {
        Assert.Equal(1f, GizmoMath.Snap(1.4f, 1f), 4);
        Assert.Equal(2f, GizmoMath.Snap(1.6f, 1f), 4);
        Assert.Equal(1.4f, GizmoMath.Snap(1.4f, 0f), 4);
    }

    [Fact]
    public void SnapAngle_RoundsToStepDegrees()
    {
        Assert.Equal(MathF.PI / 2f, GizmoMath.SnapAngle(1.6f, 90f), 3);
        Assert.Equal(0f, GizmoMath.SnapAngle(0.05f, 90f), 3);
    }

    [Fact]
    public void HoverAxis_PicksNearestWithinThreshold()
    {
        var ends = new[] { new Vector2(100, 0), new Vector2(0, 100), new Vector2(-100, 0) };
        Assert.Equal(0, GizmoMath.HoverAxis(Vector2.Zero, ends, new Vector2(50, 2)));
        Assert.Equal(1, GizmoMath.HoverAxis(Vector2.Zero, ends, new Vector2(2, 50)));
        Assert.Equal(-1, GizmoMath.HoverAxis(Vector2.Zero, ends, new Vector2(50, 50)));
    }
}
