namespace Engine.Rendering;

/// <summary>
/// Пирамида видимости (6 плоскостей) для отсечения объектов по AABB.
/// Плоскость (a,b,c,d): точка внутри, если a*x+b*y+c*z+d &gt;= 0.
/// </summary>
public sealed class Frustum
{
    private readonly Vector4[] _planes = new Vector4[6];

    public static Frustum FromViewProjection(Matrix4x4 m)
    {
        // Конвенция System.Numerics: clip = v * M (row-vector), D3D z в [0,1].
        var frustum = new Frustum();
        frustum._planes[0] = Normalize(new Vector4(m.M11 + m.M14, m.M21 + m.M24, m.M31 + m.M34, m.M41 + m.M44)); // left
        frustum._planes[1] = Normalize(new Vector4(m.M14 - m.M11, m.M24 - m.M21, m.M34 - m.M31, m.M44 - m.M41)); // right
        frustum._planes[2] = Normalize(new Vector4(m.M12 + m.M14, m.M22 + m.M24, m.M32 + m.M34, m.M42 + m.M44)); // bottom
        frustum._planes[3] = Normalize(new Vector4(m.M14 - m.M12, m.M24 - m.M22, m.M34 - m.M32, m.M44 - m.M42)); // top
        frustum._planes[4] = Normalize(new Vector4(m.M13, m.M23, m.M33, m.M43));                                 // near
        frustum._planes[5] = Normalize(new Vector4(m.M14 - m.M13, m.M24 - m.M23, m.M34 - m.M33, m.M44 - m.M43)); // far
        return frustum;
    }

    public bool Intersects(Bounds bounds)
    {
        foreach (var plane in _planes)
        {
            // «Положительная» вершина — самая дальняя вдоль нормали плоскости.
            var point = new Vector3(
                plane.X >= 0f ? bounds.Max.X : bounds.Min.X,
                plane.Y >= 0f ? bounds.Max.Y : bounds.Min.Y,
                plane.Z >= 0f ? bounds.Max.Z : bounds.Min.Z);

            if (plane.X * point.X + plane.Y * point.Y + plane.Z * point.Z + plane.W < 0f)
                return false;
        }

        return true;
    }

    private static Vector4 Normalize(Vector4 plane)
    {
        float length = new Vector3(plane.X, plane.Y, plane.Z).Length();
        return length > 1e-8f ? plane / length : plane;
    }
}
