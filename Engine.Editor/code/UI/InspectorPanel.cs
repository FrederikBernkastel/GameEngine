namespace Engine.Editor;

/// <summary>
/// Инспектор выделенного объекта: имя, активность, Transform и компоненты.
/// Правки свойств идут через контекст и попадают в undo.
/// </summary>
public sealed class InspectorPanel
{
    private readonly EditorContext _context;

    public InspectorPanel(EditorContext context) => _context = context;

    public void Draw()
    {
        ImGui.Begin("Inspector");

        var selected = _context.Selected;
        if (selected == null)
        {
            ImGui.TextDisabled("(No object selected)");
            ImGui.End();
            return;
        }

        DrawHeader(selected);
        ImGui.Separator();
        DrawTransform(selected);
        ImGui.Separator();
        DrawComponents(selected);
        ImGui.Separator();
        DrawAddComponent(selected);

        ImGui.End();
    }

    private void DrawHeader(GameObject gameObject)
    {
        string name = gameObject.Name;
        if (ImGui.InputText("Name", ref name, 128))
            gameObject.Name = name;
        Track();

        bool active = gameObject.Active;
        if (ImGui.Checkbox("Active", ref active))
        {
            _context.BeginEdit();
            gameObject.Active = active;
            _context.EndEdit();
        }
    }

    private void DrawTransform(GameObject gameObject)
    {
        var transform = gameObject.Transform;
        ImGui.TextDisabled("Transform");

        var position = transform.Position;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat3("Position", ref position, 0.05f))
            transform.Position = position;
        Track();

        var rotationDegrees = new Vector3(
            transform.Rotation.X * (180f / MathF.PI),
            transform.Rotation.Y * (180f / MathF.PI),
            transform.Rotation.Z * (180f / MathF.PI));
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat3("Rotation", ref rotationDegrees, 0.5f))
            transform.Rotation = rotationDegrees * (MathF.PI / 180f);
        Track();

        var scale = transform.Scale;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat3("Scale", ref scale, 0.05f))
            transform.Scale = scale;
        Track();
    }

    private void DrawComponents(GameObject gameObject)
    {
        foreach (var component in gameObject.Components)
        {
            switch (component)
            {
                case MeshRendererComponent meshRenderer: DrawMeshRenderer(meshRenderer); break;
                case CameraComponent camera: DrawCamera(camera); break;
                case LightComponent light: DrawLight(light); break;
                case SpinComponent spin: DrawSpin(spin); break;
            }
        }
    }

    private void DrawMeshRenderer(MeshRendererComponent meshRenderer)
    {
        ImGui.TextDisabled("Mesh Renderer");

        var items = MeshLibrary.Names.ToArray();
        int index = Array.IndexOf(items, meshRenderer.MeshId);
        if (index < 0) index = 0;
        ImGui.SetNextItemWidth(-1);
        if (items.Length > 0 && ImGui.Combo("Mesh", ref index, items, items.Length))
        {
            _context.BeginEdit();
            meshRenderer.MeshId = items[index];
            _context.EndEdit();
        }

        var textures = TextureLibrary.Names.Prepend("(none)").ToArray();
        int textureIndex = Array.IndexOf(textures, meshRenderer.TextureId);
        if (textureIndex < 0) textureIndex = 0;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.Combo("Texture", ref textureIndex, textures, textures.Length))
        {
            _context.BeginEdit();
            meshRenderer.TextureId = textureIndex == 0 ? string.Empty : textures[textureIndex];
            _context.EndEdit();
        }

        var color = meshRenderer.Color;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.ColorEdit4("Color", ref color))
            meshRenderer.Color = color;
        Track();

        bool visible = meshRenderer.Visible;
        if (ImGui.Checkbox("Visible", ref visible))
        {
            _context.BeginEdit();
            meshRenderer.Visible = visible;
            _context.EndEdit();
        }
    }

    private void DrawCamera(CameraComponent camera)
    {
        ImGui.TextDisabled("Camera");

        float fov = camera.Fov * (180f / MathF.PI);
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat("Fov (deg)", ref fov, 0.5f, 10f, 120f))
            camera.Fov = fov * (MathF.PI / 180f);
        Track();

        float near = camera.Near;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat("Near", ref near, 0.01f, 0.01f, 100f)) camera.Near = near;
        Track();

        float far = camera.Far;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat("Far", ref far, 1f, 1f, 5000f)) camera.Far = far;
        Track();

        bool isMain = camera.IsMain;
        if (ImGui.Checkbox("Main Camera", ref isMain))
        {
            _context.BeginEdit();
            camera.IsMain = isMain;
            _context.EndEdit();
        }
    }

    private void DrawLight(LightComponent light)
    {
        ImGui.TextDisabled("Light");

        var color = light.Color;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.ColorEdit3("Color", ref color))
            light.Color = color;
        Track();

        float intensity = light.Intensity;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat("Intensity", ref intensity, 0.02f, 0f, 10f)) light.Intensity = intensity;
        Track();
    }

    private void DrawSpin(SpinComponent spin)
    {
        ImGui.TextDisabled("Spin");
        var velocity = spin.AngularVelocity;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.DragFloat3("Angular Velocity", ref velocity, 0.05f))
            spin.AngularVelocity = velocity;
        Track();
    }

    private void DrawAddComponent(GameObject gameObject)
    {
        if (ImGui.Button("Add Component")) ImGui.OpenPopup("AddComponentPopup");
        if (ImGui.BeginPopup("AddComponentPopup"))
        {
            if (ImGui.MenuItem("Mesh Renderer", null, false, gameObject.GetComponent<MeshRendererComponent>() == null))
            {
                _context.BeginEdit();
                gameObject.AddComponent<MeshRendererComponent>().MeshId = "cube";
                _context.EndEdit();
            }
            if (ImGui.MenuItem("Camera", null, false, gameObject.GetComponent<CameraComponent>() == null))
            {
                _context.BeginEdit();
                gameObject.AddComponent<CameraComponent>();
                _context.EndEdit();
            }
            if (ImGui.MenuItem("Light", null, false, gameObject.GetComponent<LightComponent>() == null))
            {
                _context.BeginEdit();
                gameObject.AddComponent<LightComponent>();
                _context.EndEdit();
            }
            if (ImGui.MenuItem("Spin", null, false, gameObject.GetComponent<SpinComponent>() == null))
            {
                _context.BeginEdit();
                gameObject.AddComponent<SpinComponent>();
                _context.EndEdit();
            }
            ImGui.EndPopup();
        }
    }

    private void Track()
    {
        if (ImGui.IsItemActivated()) _context.BeginEdit();
        else if (ImGui.IsItemDeactivatedAfterEdit()) _context.EndEdit();
    }
}
