namespace Engine.SceneGraph;

/// <summary>Матрица света для directional shadow map.</summary>
public static class ShadowMatrices
{
    /// <summary>
    /// Ортографическая view-proj света, покрывающая сферу (center, radius) вдоль <paramref name="lightDirection"/>.
    /// </summary>
    public static Matrix4x4 ComputeLightViewProjection(Vector3 center, float radius, Vector3 lightDirection)
    {
        radius = MathF.Max(0.5f, radius);
        var direction = Vector3.Normalize(lightDirection);
        var eye = center - direction * (radius * 2f);
        var up = MathF.Abs(Vector3.Dot(direction, Vector3.UnitY)) > 0.99f ? Vector3.UnitZ : Vector3.UnitY;

        var view = CameraMatrices.GetView(eye, center, up);
        var projection = CameraMatrices.GetOrthographic(radius * 2f, radius * 2f, 0.1f, radius * 4f);
        return view * projection;
    }
}
