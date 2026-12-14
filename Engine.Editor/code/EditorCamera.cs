namespace Engine.Editor;

/// <summary>
/// Свободная редакторская камера (Scene view), как в Unity: позиция + углы (yaw/pitch).
/// Обзор (RMB), полёт (WASD/QE), орбита вокруг пивота (Alt+LMB), пан (MMB), приближение (колесо), фокус (F).
/// </summary>
public sealed class EditorCamera
{
    private const float LookSensitivity = 0.004f;
    private const float OrbitSensitivity = 0.01f;

    public Vector3 Position { get; set; } = new Vector3(0f, 5f, -10f);
    public float Yaw { get; set; } = 0f;
    public float Pitch { get; set; } = -0.35f;
    public float Distance { get; set; } = 10f; // дистанция орбиты (и масштаб гизмо)
    public float Fov { get; set; } = MathF.PI / 4f;
    public float Near { get; set; } = 0.1f;
    public float Far { get; set; } = 2000f;

    public Vector3 Forward
    {
        get
        {
            float cp = MathF.Cos(Pitch);
            return new Vector3(MathF.Sin(Yaw) * cp, MathF.Sin(Pitch), MathF.Cos(Yaw) * cp);
        }
    }

    public Vector3 Right
    {
        get
        {
            var right = Vector3.Cross(Vector3.UnitY, Forward);
            return right.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(right);
        }
    }

    public Vector3 Eye => Position;
    public Vector3 Target => Position + Forward * Distance;

    public Matrix4x4 GetView() => CameraMatrices.GetView(Eye, Target, Vector3.UnitY);

    public Matrix4x4 GetProjection(float aspect) => CameraMatrices.GetProjection(Fov, aspect <= 0f ? 1f : aspect, Near, Far);

    /// <summary>Обзор на месте (RMB) — как в FPS: тянем вправо — поворот вправо.</summary>
    public void Look(float dx, float dy)
    {
        Yaw += dx * LookSensitivity;
        Pitch = Math.Clamp(Pitch - dy * LookSensitivity, -1.5f, 1.5f);
    }

    /// <summary>Орбита вокруг точки перед камерой (Alt+LMB). Сцена следует за курсором.</summary>
    public void Orbit(float dx, float dy)
    {
        var pivot = Position + Forward * Distance;
        Yaw += dx * OrbitSensitivity;
        Pitch = Math.Clamp(Pitch - dy * OrbitSensitivity, -1.5f, 1.5f);
        Position = pivot - Forward * Distance;
    }

    /// <summary>Панорамирование в плоскости камеры (MMB). Сцена следует за курсором.</summary>
    public void Pan(float dx, float dy)
    {
        float scale = MathF.Max(0.5f, Distance) * 0.0015f;
        Position += (-Right * dx + Vector3.UnitY * dy) * scale;
    }

    /// <summary>Приближение/отдаление по направлению взгляда (колесо).</summary>
    public void Zoom(float wheel)
    {
        float step = MathF.Max(0.5f, Distance) * 0.1f;
        Position += Forward * (wheel * step);
    }

    /// <summary>Полёт (RMB + WASD/QE). Компоненты в [-1..1].</summary>
    public void Move(float right, float up, float forward, float speed, float dt)
        => Position += (Right * right + Vector3.UnitY * up + Forward * forward) * (speed * dt);

    /// <summary>Кадрировать сферу: центр + радиус.</summary>
    public void Frame(Vector3 center, float radius)
    {
        Distance = Math.Clamp(radius * 2.5f, 2f, 200f);
        Position = center - Forward * Distance;
    }

    /// <summary>Фокус на точке (F): камера смотрит на неё с дистанции <see cref="Distance"/>.</summary>
    public void Focus(Vector3 point)
    {
        Distance = Math.Clamp(Distance, 2f, 50f);
        Position = point - Forward * Distance;
    }
}
