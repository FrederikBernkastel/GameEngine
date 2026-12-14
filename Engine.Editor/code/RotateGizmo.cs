namespace Engine.Editor;

/// <summary>Гизмо вращения: 3 кольца; тянешь — вращаешь объект вокруг оси.</summary>
public sealed class RotateGizmo
{
    private const int Segments = 48;
    private static readonly Vector4[] Colors =
    {
        new(0.95f, 0.3f, 0.3f, 1f),
        new(0.4f, 0.9f, 0.4f, 1f),
        new(0.4f, 0.55f, 1.0f, 1f)
    };

    private int _activeAxis = -1;
    private Vector3 _startRotation;
    private float _startAngle;

    public bool Update(EditorContext context, Matrix4x4 viewProj, Vector2 rectMin, Vector2 rectSize, bool hovered, Vector2 mouse)
    {
        if (context.Selected is not { } selected || context.ViewMode != ViewMode.Scene)
        {
            _activeAxis = -1;
            return false;
        }

        var axes = new Vector3[3];
        GizmoMath.GetAxes(context.GizmoSpace == GizmoSpace.Local, selected.Transform.Rotation, axes);

        var origin = selected.Transform.WorldMatrix.Translation;
        float radius = MathF.Max(0.5f, Vector3.Distance(origin, context.Camera.Eye) * 0.15f);

        if (!RayPicking.WorldToScreen(origin, viewProj, rectMin, rectSize, out var center))
            return false;

        var rings = new Vector2[3][];
        for (int axis = 0; axis < 3; axis++)
        {
            var reference = MathF.Abs(axes[axis].Y) > 0.9f ? Vector3.UnitZ : Vector3.UnitY;
            var u = Vector3.Normalize(Vector3.Cross(axes[axis], reference));
            var v = Vector3.Cross(axes[axis], u);

            var ring = new Vector2[Segments + 1];
            for (int i = 0; i <= Segments; i++)
            {
                float angle = 2f * MathF.PI * i / Segments;
                var world = origin + (u * MathF.Cos(angle) + v * MathF.Sin(angle)) * radius;
                ring[i] = RayPicking.WorldToScreen(world, viewProj, rectMin, rectSize, out var screen) ? screen : center;
            }
            rings[axis] = ring;
        }

        int hoveredAxis = _activeAxis >= 0 ? _activeAxis : HoverRing(rings, mouse);

        var draw = ImGui.GetWindowDrawList();
        for (int axis = 0; axis < 3; axis++)
        {
            var c = Colors[axis];
            uint packed = ImGui.GetColorU32(new Vector4(c.X, c.Y, c.Z, 1f));
            float thickness = hoveredAxis == axis ? 4f : 2f;
            for (int i = 0; i < Segments; i++)
                draw.AddLine(rings[axis][i], rings[axis][i + 1], packed, thickness);
        }

        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && hovered && hoveredAxis >= 0)
        {
            _activeAxis = hoveredAxis;
            _startRotation = selected.Transform.Rotation;
            _startAngle = GizmoMath.AngleAround(center, mouse);
        }

        if (_activeAxis >= 0 && ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            float angle = GizmoMath.AngleAround(center, mouse);
            float sign = MathF.Sign(Vector3.Dot(context.Camera.Forward, axes[_activeAxis]));
            if (sign == 0f) sign = 1f;
            float delta = -sign * GizmoMath.UnwrapDelta(angle - _startAngle);

            var rotation = _startRotation;
            switch (_activeAxis)
            {
                case 0: rotation.X = _startRotation.X + delta; break;
                case 1: rotation.Y = _startRotation.Y + delta; break;
                default: rotation.Z = _startRotation.Z + delta; break;
            }

            if (context.SnapEnabled)
            {
                switch (_activeAxis)
                {
                    case 0: rotation.X = GizmoMath.SnapAngle(rotation.X, 15f); break;
                    case 1: rotation.Y = GizmoMath.SnapAngle(rotation.Y, 15f); break;
                    default: rotation.Z = GizmoMath.SnapAngle(rotation.Z, 15f); break;
                }
            }

            context.BeginEdit();
            selected.Transform.Rotation = rotation;
        }
        else if (_activeAxis >= 0 && ImGui.IsMouseReleased(ImGuiMouseButton.Left))
        {
            context.EndEdit();
            _activeAxis = -1;
        }

        return _activeAxis >= 0 || (hovered && hoveredAxis >= 0);
    }

    private static int HoverRing(Vector2[][] rings, Vector2 mouse)
    {
        int best = -1;
        float bestDistance = 8f;
        for (int axis = 0; axis < rings.Length; axis++)
        {
            var ring = rings[axis];
            for (int i = 0; i < ring.Length - 1; i++)
            {
                float distance = GizmoMath.DistanceToSegment(mouse, ring[i], ring[i + 1]);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = axis;
                }
            }
        }

        return best;
    }
}
