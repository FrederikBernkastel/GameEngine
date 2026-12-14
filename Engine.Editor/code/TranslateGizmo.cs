namespace Engine.Editor;

/// <summary>
/// Гизмо перемещения: три оси, рисуются поверх вьюпорта через ImGui DrawList.
/// Перетаскивание — по ближайшей точке на оси к лучу мыши (линия/луч).
/// </summary>
public sealed class TranslateGizmo
{
    private static readonly Vector4[] Colors =
    {
        new(0.95f, 0.3f, 0.3f, 1f),
        new(0.4f, 0.9f, 0.4f, 1f),
        new(0.4f, 0.55f, 1.0f, 1f)
    };

    private int _activeAxis = -1;
    private Vector3 _startPosition;
    private float _startParam;

    public bool IsDragging => _activeAxis >= 0;

    /// <summary>Возвращает true, если гизмо захватил мышь (клик не должен менять выделение).</summary>
    public bool Update(EditorContext context, Matrix4x4 viewProj, Vector2 rectMin, Vector2 rectSize, bool hovered, Vector2 mouse)
    {
        if (context.Selected is not { } selected || context.ViewMode != ViewMode.Scene)
        {
            _activeAxis = -1;
            return false;
        }

        var axes = new Vector3[3];
        GizmoMath.GetAxes(context.GizmoSpace == GizmoSpace.Local, selected.Transform.Rotation, axes);

        // Мировая позиция (а не локальная) — иначе для объектов с родителем гизмо встаёт не туда.
        var origin = selected.Transform.WorldMatrix.Translation;
        // Экранно-постоянный размер: масштаб от дистанции до камеры, а не от поля Distance.
        float scale = MathF.Max(0.5f, Vector3.Distance(origin, context.Camera.Eye) * 0.15f);

        if (!RayPicking.WorldToScreen(origin, viewProj, rectMin, rectSize, out var originScreen))
            return false;

        var ends = new Vector2[3];
        for (int i = 0; i < 3; i++)
            if (!RayPicking.WorldToScreen(origin + axes[i] * scale, viewProj, rectMin, rectSize, out ends[i]))
                ends[i] = originScreen;

        int hoveredAxis = _activeAxis >= 0 ? _activeAxis : HoverAxis(originScreen, ends, mouse);

        var draw = ImGui.GetWindowDrawList();
        for (int i = 0; i < 3; i++)
        {
            var color = Colors[i];
            uint packed = ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, 1f));
            draw.AddLine(originScreen, ends[i], packed, hoveredAxis == i ? 4f : 2f);
            draw.AddCircleFilled(ends[i], 6f, packed);
        }

        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && hovered && hoveredAxis >= 0)
        {
            _activeAxis = hoveredAxis;
            _startPosition = selected.Transform.Position;
            _startParam = ClosestParameter(_startPosition, axes[_activeAxis], mouse, viewProj, rectMin, rectSize);
        }

        if (_activeAxis >= 0 && ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            float param = ClosestParameter(_startPosition, axes[_activeAxis], mouse, viewProj, rectMin, rectSize);
            var axis = axes[_activeAxis];
            var position = _startPosition + axis * (param - _startParam);
            if (context.SnapEnabled)
                position = SnapPosition(position, axis);

            context.BeginEdit();
            selected.Transform.Position = position;
        }
        else if (_activeAxis >= 0 && ImGui.IsMouseReleased(ImGuiMouseButton.Left))
        {
            context.EndEdit();
            _activeAxis = -1;
        }

        return _activeAxis >= 0 || (hovered && hoveredAxis >= 0);
    }

    private static Vector3 SnapPosition(Vector3 position, Vector3 axis)
    {
        const float step = 1f;
        if (axis.X != 0f) position.X = GizmoMath.Snap(position.X, step);
        if (axis.Y != 0f) position.Y = GizmoMath.Snap(position.Y, step);
        if (axis.Z != 0f) position.Z = GizmoMath.Snap(position.Z, step);
        return position;
    }

    private static int HoverAxis(Vector2 origin, Vector2[] ends, Vector2 mouse)
    {
        int best = -1;
        float bestDistance = 8f;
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

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float lengthSquared = ab.LengthSquared();
        if (lengthSquared < 1e-6f)
            return Vector2.Distance(point, a);

        float t = Math.Clamp(Vector2.Dot(point - a, ab) / lengthSquared, 0f, 1f);
        return Vector2.Distance(point, a + ab * t);
    }

    private static float ClosestParameter(Vector3 linePoint, Vector3 axis, Vector2 mouse, Matrix4x4 viewProj, Vector2 rectMin, Vector2 rectSize)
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
