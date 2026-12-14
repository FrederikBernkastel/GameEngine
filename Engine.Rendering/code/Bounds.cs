namespace Engine.Rendering;

/// <summary>
/// Осевой AABB (локальные координаты). Используется для пикинга и рамок.
/// </summary>
public readonly struct Bounds
{
    public readonly Vector3 Min;
    public readonly Vector3 Max;

    public Bounds(Vector3 min, Vector3 max)
    {
        Min = min;
        Max = max;
    }

    public Vector3 Center => (Min + Max) * 0.5f;
    public Vector3 Extents => (Max - Min) * 0.5f;

    public static Bounds FromVertices(Vertex[] vertices)
    {
        if (vertices.Length == 0)
            return new Bounds(Vector3.Zero, Vector3.Zero);

        var min = vertices[0].Position;
        var max = vertices[0].Position;
        for (int i = 1; i < vertices.Length; i++)
        {
            var p = vertices[i].Position;
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }

        return new Bounds(min, max);
    }

    /// <summary>Пересечение луча (origin + t*dir) с AABB (slab-метод). dir нормализуется снаружи.</summary>
    public bool IntersectsRay(Vector3 origin, Vector3 dir, out float distance)
    {
        distance = 0f;
        float tMin = 0f;
        float tMax = float.MaxValue;

        for (int axis = 0; axis < 3; axis++)
        {
            float o = Get(origin, axis);
            float d = Get(dir, axis);
            float min = Get(Min, axis);
            float max = Get(Max, axis);

            if (MathF.Abs(d) < 1e-8f)
            {
                if (o < min || o > max)
                    return false;
            }
            else
            {
                float inv = 1f / d;
                float t1 = (min - o) * inv;
                float t2 = (max - o) * inv;
                if (t1 > t2)
                    (t1, t2) = (t2, t1);

                tMin = MathF.Max(tMin, t1);
                tMax = MathF.Min(tMax, t2);
                if (tMin > tMax)
                    return false;
            }
        }

        distance = tMin;
        return true;
    }

    /// <summary>Трансформация AABB (по 8 углам) — охватывающий бокс повёрнутого/масштабированного объёма.</summary>
    public Bounds Transform(Matrix4x4 matrix)
    {
        var min = Vector3.Transform(new Vector3(Min.X, Min.Y, Min.Z), matrix);
        var max = min;

        void Include(Vector3 point)
        {
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }

        Include(Vector3.Transform(new Vector3(Max.X, Min.Y, Min.Z), matrix));
        Include(Vector3.Transform(new Vector3(Min.X, Max.Y, Min.Z), matrix));
        Include(Vector3.Transform(new Vector3(Max.X, Max.Y, Min.Z), matrix));
        Include(Vector3.Transform(new Vector3(Min.X, Min.Y, Max.Z), matrix));
        Include(Vector3.Transform(new Vector3(Max.X, Min.Y, Max.Z), matrix));
        Include(Vector3.Transform(new Vector3(Min.X, Max.Y, Max.Z), matrix));
        Include(Vector3.Transform(new Vector3(Max.X, Max.Y, Max.Z), matrix));

        return new Bounds(min, max);
    }

    public static Bounds Union(Bounds a, Bounds b)
        => new(Vector3.Min(a.Min, b.Min), Vector3.Max(a.Max, b.Max));

    private static float Get(Vector3 v, int axis) => axis switch
    {
        0 => v.X,
        1 => v.Y,
        _ => v.Z
    };
}
