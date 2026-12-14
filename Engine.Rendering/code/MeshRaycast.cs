namespace Engine.Rendering;

/// <summary>
/// Точное пересечение луча с мешем: AABB как broad-phase + перебор треугольников (Möller–Trumbore).
/// Работает в ЛОКАЛЬНЫХ координатах меша — луч должен быть приведён к ним вызывающей стороной.
/// </summary>
public static class MeshRaycast
{
    public static bool Intersect(MeshData mesh, Vector3 origin, Vector3 direction, out float distance)
    {
        distance = 0f;

        if (!mesh.MeshBounds.IntersectsRay(origin, direction, out _))
            return false;

        var vertices = mesh.Vertices;
        var indices = mesh.Indices;
        float best = float.MaxValue;
        bool hit = false;

        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            var a = vertices[indices[i]].Position;
            var b = vertices[indices[i + 1]].Position;
            var c = vertices[indices[i + 2]].Position;

            if (MollerTrumbore(origin, direction, a, b, c, out float t) && t < best)
            {
                best = t;
                hit = true;
            }
        }

        distance = best;
        return hit;
    }

    private static bool MollerTrumbore(Vector3 origin, Vector3 dir, Vector3 a, Vector3 b, Vector3 c, out float t)
    {
        t = 0f;
        var edge1 = b - a;
        var edge2 = c - a;
        var pvec = Vector3.Cross(dir, edge2);
        float det = Vector3.Dot(edge1, pvec);
        if (MathF.Abs(det) < 1e-9f)
            return false; // луч параллелен плоскости треугольника

        float invDet = 1f / det;
        var tvec = origin - a;

        float u = Vector3.Dot(tvec, pvec) * invDet;
        if (u < 0f || u > 1f)
            return false;

        var qvec = Vector3.Cross(tvec, edge1);
        float v = Vector3.Dot(dir, qvec) * invDet;
        if (v < 0f || u + v > 1f)
            return false;

        t = Vector3.Dot(edge2, qvec) * invDet;
        return t >= 0f;
    }
}
