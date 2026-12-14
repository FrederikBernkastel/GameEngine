namespace Engine.SceneGraph;

/// <summary>
/// Камера сцены. Матрицы вычисляются из <see cref="Transform"/> владельца.
/// </summary>
public class CameraComponent : Component
{
    public float Fov { get; set; } = MathF.PI / 4f;
    public float Near { get; set; } = 0.1f;
    public float Far { get; set; } = 100f;
    public bool IsMain { get; set; }

    public Matrix4x4 GetView()
    {
        var transform = Owner?.Transform;
        if (transform == null)
            return Matrix4x4.Identity;

        var rotation = Quaternion.CreateFromYawPitchRoll(transform.Rotation.Y, transform.Rotation.X, transform.Rotation.Z);
        var forward = Vector3.Transform(Vector3.UnitZ, rotation);
        var up = Vector3.Transform(Vector3.UnitY, rotation);
        var target = transform.Position + forward;

        return CameraMatrices.GetView(transform.Position, target, up);
    }

    public Matrix4x4 GetProjection(float aspect)
        => CameraMatrices.GetProjection(Fov, aspect <= 0f ? 1f : aspect, Near, Far);
}
