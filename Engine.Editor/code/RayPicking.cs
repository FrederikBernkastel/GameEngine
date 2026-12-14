namespace Engine.Editor;

/// <summary>
/// Пикинг объектов сцены по экранным координатам (луч из камеры + AABB мешей).
/// </summary>
public static class RayPicking
{
    public static bool ScreenToRay(Vector2 screenPos, Vector2 viewportSize, Matrix4x4 viewProj, out Vector3 origin, out Vector3 direction)
    {
        origin = Vector3.Zero;
        direction = Vector3.UnitZ;

        if (viewportSize.X < 1f || viewportSize.Y < 1f)
            return false;
        if (!Matrix4x4.Invert(viewProj, out var inverse))
            return false;

        float ndcX = (screenPos.X / viewportSize.X) * 2f - 1f;
        float ndcY = 1f - (screenPos.Y / viewportSize.Y) * 2f;

        var nearH = Vector4.Transform(new Vector4(ndcX, ndcY, 0f, 1f), inverse);
        var farH = Vector4.Transform(new Vector4(ndcX, ndcY, 1f, 1f), inverse);
        if (MathF.Abs(nearH.W) < 1e-8f || MathF.Abs(farH.W) < 1e-8f)
            return false;

        nearH /= nearH.W;
        farH /= farH.W;

        origin = new Vector3(nearH.X, nearH.Y, nearH.Z);
        var far = new Vector3(farH.X, farH.Y, farH.Z);
        if (Vector3.DistanceSquared(origin, far) < 1e-9f)
            return false;

        direction = Vector3.Normalize(far - origin);
        return true;
    }

    public static GameObject? Pick(Scene scene, Matrix4x4 viewProj, Vector2 screenPos, Vector2 viewportSize)
    {
        if (!ScreenToRay(screenPos, viewportSize, viewProj, out var origin, out var direction))
            return null;

        GameObject? best = null;
        float bestDistance = float.MaxValue;

        foreach (var gameObject in scene.GameObjects)
        {
            if (!gameObject.Active)
                continue;

            var renderer = gameObject.GetComponent<MeshRendererComponent>();
            if (renderer == null || !renderer.Visible)
                continue;

            var data = MeshLibrary.Get(renderer.MeshId);
            if (data == null)
                continue;

            var world = gameObject.Transform.WorldMatrix;
            if (!Matrix4x4.Invert(world, out var inverseWorld))
                continue;

            var localOrigin = Vector3.Transform(origin, inverseWorld);
            var localDir = Vector3.TransformNormal(direction, inverseWorld);

            // Точное пересечение по треугольникам (внутри — AABB broad-phase).
            if (!MeshRaycast.Intersect(data, localOrigin, localDir, out float localT))
                continue;

            // Приводим к мировой дистанции, чтобы корректно сравнивать объекты с разным масштабом.
            var worldHit = Vector3.Transform(localOrigin + localDir * localT, world);
            float worldDistance = Vector3.Distance(origin, worldHit);
            if (worldDistance < bestDistance)
            {
                bestDistance = worldDistance;
                best = gameObject;
            }
        }

        return best;
    }

    /// <summary>
    /// Проекция мировой точки в экранные координаты внутри прямоугольника вьюпорта.
    /// </summary>
    public static bool WorldToScreen(Vector3 world, Matrix4x4 viewProj, Vector2 rectMin, Vector2 rectSize, out Vector2 screen)
    {
        var clip = Vector4.Transform(new Vector4(world, 1f), viewProj);
        if (clip.W <= 1e-6f)
        {
            screen = default;
            return false;
        }

        float ndcX = clip.X / clip.W;
        float ndcY = clip.Y / clip.W;
        screen = new Vector2(
            (ndcX * 0.5f + 0.5f) * rectSize.X + rectMin.X,
            (1f - (ndcY * 0.5f + 0.5f)) * rectSize.Y + rectMin.Y);
        return true;
    }
}
