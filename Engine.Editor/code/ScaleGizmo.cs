namespace Engine.Editor;

/// <summary>
/// Гизмо масштаба: 3 оси с квадратными ручками (масштаб по оси) + центральная ручка (равномерный масштаб).
/// </summary>
public sealed class ScaleGizmo
{
    private static readonly Vector4[] Colors =
    {
        new(0.95f, 0.3f, 0.3f, 1f),
        new(0.4f, 0.9f, 0.4f, 1f),
        new(0.4f, 0.55f, 1.0f, 1f)
    };

    private int _activeAxis = -1;
    private bool _uniform;
    private Vector3 _startScale;
    private float _startParam;
    private float _uniformStartDistance;

    public bool Update(EditorContext context, Matrix4x4 viewProj, Vector2 rectMin, Vector2 rectSize, bool hovered, Vector2 mouse)
    {
        if (context.Selected is not { } selected || context.ViewMode != ViewMode.Scene)
        {
            _activeAxis = -1;
            _uniform = false;
            return false;
        }

        var axes = new Vector3[3];
        GizmoMath.GetAxes(context.GizmoSpace == GizmoSpace.Local, selected.Transform.Rotation, axes);

        var origin = selected.Transform.WorldMatrix.Translation;
        float scale = MathF.Max(0.5f, Vector3.Distance(origin, context.Camera.Eye) * 0.15f);

        if (!RayPicking.WorldToScreen(origin, viewProj, rectMin, rectSize, out var originScreen))
            return false;

        var ends = new Vector2[3];
        for (int i = 0; i < 3; i++)
            if (!RayPicking.WorldToScreen(origin + axes[i] * scale, viewProj, rectMin, rectSize, out ends[i]))
                ends[i] = originScreen;

        bool active = _activeAxis >= 0 || _uniform;
        int hoveredAxis = active ? _activeAxis : GizmoMath.HoverAxis(originScreen, ends, mouse);
        bool uniformHover = !active && hoveredAxis < 0 && Vector2.Distance(mouse, originScreen) < 9f;

        var draw = ImGui.GetWindowDrawList();
        for (int i = 0; i < 3; i++)
        {
            var c = Colors[i];
            uint packed = ImGui.GetColorU32(new Vector4(c.X, c.Y, c.Z, 1f));
            draw.AddLine(originScreen, ends[i], packed, hoveredAxis == i ? 4f : 2f);
            draw.AddRectFilled(ends[i] - new Vector2(5, 5), ends[i] + new Vector2(5, 5), packed);
        }

        uint centerColor = ImGui.GetColorU32(new Vector4(0.85f, 0.85f, 0.90f, 1f));
        float centerHalf = (_uniform || uniformHover) ? 7f : 5f;
        draw.AddRectFilled(originScreen - new Vector2(centerHalf, centerHalf), originScreen + new Vector2(centerHalf, centerHalf), centerColor);

        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && hovered && (hoveredAxis >= 0 || uniformHover))
        {
            _startScale = selected.Transform.Scale;
            if (uniformHover)
            {
                _uniform = true;
                _uniformStartDistance = MathF.Max(1f, Vector2.Distance(mouse, originScreen));
            }
            else
            {
                _activeAxis = hoveredAxis;
                _startParam = GizmoMath.ClosestParameterOnAxis(origin, axes[_activeAxis], mouse, viewProj, rectMin, rectSize);
            }
        }

        if ((_activeAxis >= 0 || _uniform) && ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            context.BeginEdit();
            if (_uniform)
            {
                float factor = MathF.Max(0.01f, Vector2.Distance(mouse, originScreen) / _uniformStartDistance);
                selected.Transform.Scale = ScaleUniform(_startScale, factor, context.SnapEnabled);
            }
            else
            {
                float delta = GizmoMath.ClosestParameterOnAxis(origin, axes[_activeAxis], mouse, viewProj, rectMin, rectSize) - _startParam;
                selected.Transform.Scale = ScaleAxis(_startScale, _activeAxis, delta, context.SnapEnabled);
            }
        }
        else if ((_activeAxis >= 0 || _uniform) && ImGui.IsMouseReleased(ImGuiMouseButton.Left))
        {
            context.EndEdit();
            _activeAxis = -1;
            _uniform = false;
        }

        return _activeAxis >= 0 || _uniform || (hovered && (hoveredAxis >= 0 || uniformHover));
    }

    private static float ApplyScale(float value, bool snap)
        => MathF.Max(0.01f, snap ? GizmoMath.Snap(value, 0.25f) : value);

    private static Vector3 ScaleAxis(Vector3 start, int axis, float delta, bool snap)
    {
        var result = start;
        switch (axis)
        {
            case 0: result.X = ApplyScale(start.X + delta, snap); break;
            case 1: result.Y = ApplyScale(start.Y + delta, snap); break;
            default: result.Z = ApplyScale(start.Z + delta, snap); break;
        }
        return result;
    }

    private static Vector3 ScaleUniform(Vector3 start, float factor, bool snap)
        => new(
            ApplyScale(start.X * factor, snap),
            ApplyScale(start.Y * factor, snap),
            ApplyScale(start.Z * factor, snap));
}
