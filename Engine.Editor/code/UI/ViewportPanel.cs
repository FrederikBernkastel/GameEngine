namespace Engine.Editor;

/// <summary>
/// Вьюпорт: вывод текстуры сцены, управление камерой (как в Unity), выбор объектов кликом и гизмо перемещения.
/// </summary>
public sealed class ViewportPanel
{
    private const float FlySpeed = 8f;

    private readonly EditorContext _context;
    private readonly TranslateGizmo _gizmo = new();
    private readonly RotateGizmo _rotateGizmo = new();
    private readonly ScaleGizmo _scaleGizmo = new();

    public IRenderTarget? RenderTarget { get; set; }
    public Vector2 CurrentSize { get; private set; } = new(1280, 720);
    public float Fps { get; set; }

    public ViewportPanel(EditorContext context) => _context = context;

    public void Draw(float deltaTime)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(0, 0));
        ImGui.Begin("Viewport", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground);

        DrawToolbar();

        var avail = ImGui.GetContentRegionAvail();
        if (avail.X < 1) avail.X = 1;
        if (avail.Y < 1) avail.Y = 1;
        CurrentSize = avail;

        if (RenderTarget != null)
        {
            var canvasPos = ImGui.GetCursorScreenPos();
            // Стандартный рендер D3D11 в текстуру уже ориентирован верно — UV по умолчанию.
            ImGui.Image(RenderTarget.NativeShaderResourceView, CurrentSize);

            // ImGui.Image не интерактивен — накладываем невидимую кнопку для hover/active/drag.
            ImGui.SetCursorScreenPos(canvasPos);
            ImGui.InvisibleButton("##viewport_canvas", CurrentSize,
                ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle);

            HandleInput(deltaTime, CurrentSize);
        }
        else
        {
            ImGui.Text("No Render Target");
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }

    private void DrawToolbar()
    {
        if (ImGui.Button("Play")) _context.Play();
        ImGui.SameLine();
        if (ImGui.Button("Pause")) _context.Pause();
        ImGui.SameLine();
        if (ImGui.Button("Stop")) _context.Stop();
        ImGui.SameLine();
        ImGui.TextDisabled($"| {_context.PlayState} |");
        ImGui.SameLine();

        DrawModeButton("Scene", ViewMode.Scene);
        ImGui.SameLine();
        DrawModeButton("Game", ViewMode.Game);
        ImGui.SameLine();
        bool wireframe = _context.Wireframe;
        if (ImGui.Checkbox("Wireframe", ref wireframe)) _context.Wireframe = wireframe;
        ImGui.SameLine();
        bool snap = _context.SnapEnabled;
        if (ImGui.Checkbox("Snap", ref snap)) _context.SnapEnabled = snap;
        ImGui.SameLine();
        bool localSpace = _context.GizmoSpace == GizmoSpace.Local;
        if (ImGui.Checkbox("Local", ref localSpace)) _context.GizmoSpace = localSpace ? GizmoSpace.Local : GizmoSpace.World;
        ImGui.SameLine();
        ImGui.TextDisabled($"| {Fps:0} FPS | objects: {_context.Scene.GameObjects.Count}");

        ImGui.SameLine();
        var background = SettingsManager.Current.BackgroundColorVector;
        if (ImGui.ColorEdit4("BG", ref background, ImGuiColorEditFlags.NoInputs))
            SettingsManager.Current.BackgroundColor = new[] { background.X, background.Y, background.Z, background.W };

        ImGui.SameLine();
        var options = new[] { 1, 2, 4, 8 };
        int msaaIndex = Array.IndexOf(options, SettingsManager.Current.MSAASamples);
        if (msaaIndex < 0) msaaIndex = 0;
        ImGui.SetNextItemWidth(70);
        if (ImGui.Combo("##msaa", ref msaaIndex, new[] { "MSAA 1x", "2x", "4x", "8x" }, 4))
        {
            SettingsManager.Current.MSAASamples = options[msaaIndex];
            _context.RequestMSAAChange(options[msaaIndex]);
        }

        ImGui.SameLine();
        bool sky = SettingsManager.Current.SkyEnabled;
        if (ImGui.Checkbox("Sky", ref sky)) SettingsManager.Current.SkyEnabled = sky;

        ImGui.SameLine();
        bool cubeSky = SettingsManager.Current.SkyboxEnabled;
        if (ImGui.Checkbox("CubeSky", ref cubeSky)) SettingsManager.Current.SkyboxEnabled = cubeSky;

        ImGui.SameLine();
        var skyboxNames = SkyboxLibrary.Names.ToArray();
        int skyboxIndex = Array.IndexOf(skyboxNames, SettingsManager.Current.SkyboxId);
        if (skyboxIndex < 0) skyboxIndex = 0;
        ImGui.SetNextItemWidth(130);
        if (skyboxNames.Length > 0 && ImGui.Combo("##skybox", ref skyboxIndex, skyboxNames, skyboxNames.Length))
            SettingsManager.Current.SkyboxId = skyboxNames[skyboxIndex];

        ImGui.SameLine();
        bool shadows = SettingsManager.Current.ShadowsEnabled;
        if (ImGui.Checkbox("Shadows", ref shadows)) SettingsManager.Current.ShadowsEnabled = shadows;
    }

    private void DrawModeButton(string label, ViewMode mode)
    {
        bool selected = _context.ViewMode == mode;
        if (selected) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.25f, 0.45f, 0.85f, 1f));
        if (ImGui.Button(label)) _context.ViewMode = mode;
        if (selected) ImGui.PopStyleColor();
    }

    private void HandleInput(float deltaTime, Vector2 size)
    {
        var io = ImGui.GetIO();
        bool hovered = ImGui.IsItemHovered();
        bool active = ImGui.IsItemActive();
        var rectMin = ImGui.GetItemRectMin();

        float aspect = size.Y > 0 ? size.X / size.Y : 1f;
        var (view, projection, _) = _context.GetCameraMatrices(aspect);
        var viewProj = view * projection;

        bool sceneView = _context.ViewMode == ViewMode.Scene;
        var camera = _context.Camera;

        if (sceneView)
        {
            bool rmb = ImGui.IsMouseDown(ImGuiMouseButton.Right);
            bool alt = io.KeyAlt;

            // RMB — обзор на месте; удерживая RMB — полёт (WASD/QE, Shift ускоряет).
            if (active && rmb && !alt)
                camera.Look(io.MouseDelta.X, io.MouseDelta.Y);

            if (active && rmb)
                HandleFly(camera, io, deltaTime);

            // Alt+LMB — орбита; MMB — пан.
            if (active && alt && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
                camera.Orbit(io.MouseDelta.X, io.MouseDelta.Y);
            else if (active && ImGui.IsMouseDragging(ImGuiMouseButton.Middle))
                camera.Pan(io.MouseDelta.X, io.MouseDelta.Y);

            if (hovered && io.MouseWheel != 0f)
                camera.Zoom(io.MouseWheel);
        }

        bool gizmoCaptured = false;
        if (sceneView)
        {
            if (hovered)
            {
                if (ImGui.IsKeyPressed(ImGuiKey.W)) _context.GizmoMode = GizmoMode.Translate;
                if (ImGui.IsKeyPressed(ImGuiKey.E)) _context.GizmoMode = GizmoMode.Rotate;
                if (ImGui.IsKeyPressed(ImGuiKey.R)) _context.GizmoMode = GizmoMode.Scale;
                if (ImGui.IsKeyPressed(ImGuiKey.X))
                    _context.GizmoSpace = _context.GizmoSpace == GizmoSpace.World ? GizmoSpace.Local : GizmoSpace.World;
            }

            var gizmoHover = hovered && !io.KeyAlt;
            gizmoCaptured = _context.GizmoMode switch
            {
                GizmoMode.Rotate => _rotateGizmo.Update(_context, viewProj, rectMin, size, gizmoHover, io.MousePos),
                GizmoMode.Scale => _scaleGizmo.Update(_context, viewProj, rectMin, size, gizmoHover, io.MousePos),
                _ => _gizmo.Update(_context, viewProj, rectMin, size, gizmoHover, io.MousePos)
            };

            if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !io.KeyAlt && !gizmoCaptured)
            {
                var local = io.MousePos - rectMin;
                _context.Selected = RayPicking.Pick(_context.Scene, viewProj, local, size);
            }
        }

        if (hovered && ImGui.IsKeyPressed(ImGuiKey.F))
        {
            if (_context.Selected is { } selected)
                _context.Camera.Focus(selected.Transform.WorldMatrix.Translation);
            else
                _context.FrameAll();
        }
    }

    private static void HandleFly(EditorCamera camera, ImGuiIOPtr io, float dt)
    {
        float right = (ImGui.IsKeyDown(ImGuiKey.D) ? 1f : 0f) - (ImGui.IsKeyDown(ImGuiKey.A) ? 1f : 0f);
        float forward = (ImGui.IsKeyDown(ImGuiKey.W) ? 1f : 0f) - (ImGui.IsKeyDown(ImGuiKey.S) ? 1f : 0f);
        float up = (ImGui.IsKeyDown(ImGuiKey.E) ? 1f : 0f) - (ImGui.IsKeyDown(ImGuiKey.Q) ? 1f : 0f);

        if (right == 0f && forward == 0f && up == 0f)
            return;

        float speed = FlySpeed * (io.KeyShift ? 3f : 1f);
        camera.Move(right, up, forward, speed, dt);
    }
}
