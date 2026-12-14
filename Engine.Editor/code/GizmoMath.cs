namespace Engine.Editor;

/// <summary>Общая экранная математика гизмо (чистые функции — тестируемы без ImGui).</summary>
public static class GizmoMath
{
    public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float lengthSquared = ab.LengthSquared();
        if (lengthSquared < 1e-6f)
            return Vector2.Distance(point, a);

        float t = Math.Clamp(Vector2.Dot(point - a, ab) / lengthSquared, 0f, 1f);
        return Vector2.Distance(point, a + ab * t);
    }

    /// <summary>Угол точки относительно центра (радианы).</summary>
    public static float AngleAround(Vector2 center, Vector2 point)
        => MathF.Atan2(point.Y - center.Y, point.X - center.X);

    /// <summary>Нормализация разности углов в диапазон (-π, π].</summary>
    public static float UnwrapDelta(float delta)
    {
        while (delta > MathF.PI) delta -= 2f * MathF.PI;
        while (delta < -MathF.PI) delta += 2f * MathF.PI;
        return delta;
    }

    public static int HoverAxis(Vector2 origin, Vector2[] ends, Vector2 mouse, float threshold = 8f)
    {
        int best = -1;
        float bestDistance = threshold;
        for (int i = 0; i < ends.Length; i++)
        {
            float distance = DistanceToSegment(mouse, origin, ends[i]);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    /// <summary>Округление к шагу (для снаппинга). step&lt;=0 — без изменений.</summary>
    public static float Snap(float value, float step)
        => step <= 0f ? value : MathF.Round(value / step) * step;

    /// <summary>Снаппинг угла (радианы) к шагу в градусах.</summary>
    public static float SnapAngle(float radians, float stepDegrees)
    {
        if (stepDegrees <= 0f)
            return radians;
        float step = stepDegrees * (MathF.PI / 180f);
        return MathF.Round(radians / step) * step;
    }

    /// <summary>Оси гизмо: мировые или локальные (по повороту объекта в Euler-углах).</summary>
    public static void GetAxes(bool local, Vector3 rotationEuler, Vector3[] result)
    {
        if (!local)
        {
            result[0] = Vector3.UnitX;
            result[1] = Vector3.UnitY;
            result[2] = Vector3.UnitZ;
            return;
        }

        var rotation = Quaternion.CreateFromYawPitchRoll(rotationEuler.Y, rotationEuler.X, rotationEuler.Z);
        result[0] = Vector3.Transform(Vector3.UnitX, rotation);
        result[1] = Vector3.Transform(Vector3.UnitY, rotation);
        result[2] = Vector3.Transform(Vector3.UnitZ, rotation);
    }

    /// <summary>Ближайшая точка на оси (в единицах оси) к лучу мыши.</summary>
    public static float ClosestParameterOnAxis(Vector3 linePoint, Vector3 axis, Vector2 mouse, Matrix4x4 viewProj, Vector2 rectMin, Vector2 rectSize)
    {
        if (!RayPicking.ScreenToRay(mouse - rectMin, rectSize, viewProj, out var rayOrigin, out var rayDir))
            return 0f;

        var w0 = linePoint - rayOrigin;
        float a = Vector3.Dot(axis, axis);
        float b = Vector3.Dot(axis, rayDir);
        float c = Vector3.Dot(rayDir, rayDir);
        float d = Vector3.Dot(axis, w0);
        float e = Vector3.Dot(rayDir, w0);
        float denom = a * c - b * b;
        return MathF.Abs(denom) < 1e-6f ? 0f : (b * e - c * d) / denom;
    }
}
