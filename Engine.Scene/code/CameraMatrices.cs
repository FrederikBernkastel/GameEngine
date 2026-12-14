namespace Engine.SceneGraph;

/// <summary>
/// Математика камеры (left-handed, row-major для HLSL).
/// Перенесено из Engine.Rendering: модель сцены владеет вычислением матриц камеры.
/// </summary>
public static class CameraMatrices
{
    public static Matrix4x4 GetView(Vector3 eye, Vector3 target, Vector3 up)
    {
        var direction = target - eye;
        var zaxis = direction.LengthSquared() < 1e-12f ? Vector3.UnitZ : Vector3.Normalize(direction);

        var xaxis = Vector3.Cross(up, zaxis);
        if (xaxis.LengthSquared() < 1e-8f)
        {
            // forward параллелен up — берём запасную ось, чтобы не получить NaN
            var fallback = MathF.Abs(Vector3.Dot(zaxis, Vector3.UnitY)) > 0.99f ? Vector3.UnitZ : Vector3.UnitY;
            xaxis = Vector3.Cross(fallback, zaxis);
        }
        xaxis = Vector3.Normalize(xaxis);
        var yaxis = Vector3.Cross(zaxis, xaxis);

        var view = Matrix4x4.Identity;
        view.M11 = xaxis.X; view.M12 = yaxis.X; view.M13 = zaxis.X;
        view.M21 = xaxis.Y; view.M22 = yaxis.Y; view.M23 = zaxis.Y;
        view.M31 = xaxis.Z; view.M32 = yaxis.Z; view.M33 = zaxis.Z;
        view.M41 = -Vector3.Dot(xaxis, eye);
        view.M42 = -Vector3.Dot(yaxis, eye);
        view.M43 = -Vector3.Dot(zaxis, eye);
        return view;
    }

    public static Matrix4x4 GetProjection(float fov, float aspect, float near, float far)
    {
        float yScale = 1.0f / MathF.Tan(fov * 0.5f);
        float xScale = yScale / aspect;
        float zRange = far / (far - near);

        var proj = Matrix4x4.Identity;
        proj.M11 = xScale;
        proj.M22 = yScale;
        proj.M33 = zRange;
        proj.M34 = 1.0f;
        proj.M43 = -near * zRange;
        proj.M44 = 0.0f;
        return proj;
    }

    /// <summary>Ортографическая проекция (left-handed, z в [0,1]) — для shadow map.</summary>
    public static Matrix4x4 GetOrthographic(float width, float height, float near, float far)
    {
        var proj = Matrix4x4.Identity;
        proj.M11 = 2.0f / width;
        proj.M22 = 2.0f / height;
        proj.M33 = 1.0f / (far - near);
        proj.M43 = -near / (far - near);
        proj.M44 = 1.0f;
        return proj;
    }
}
