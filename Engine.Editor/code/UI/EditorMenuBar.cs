namespace Engine.Editor;

public class EditorMenuBar
{
    public Action? OnNewProject { get; set; }
    public Action? OnSaveProject { get; set; }
    public Action? OnNewScene { get; set; }
    public Action? OnSaveScene { get; set; }
    public Action? OnLoadScene { get; set; }
    public Action? OnOpenScene { get; set; }
    public Action? OnImportObj { get; set; }
    public Action? OnImportGltf { get; set; }
    public Action? OnImportTexture { get; set; }
    public Action? OnImportSkybox { get; set; }
    public Action? OnUndo { get; set; }
    public Action? OnRedo { get; set; }
    public Action<string?>? OnCreateObject { get; set; }
    public Action? OnDeleteSelected { get; set; }
    public Func<bool>? CanUndo { get; set; }
    public Func<bool>? CanRedo { get; set; }
    public Action? OnExit { get; set; }
    public Action? OnPreferences { get; set; }

    public void Draw()
    {
        if (ImGui.BeginMenuBar())
        {
            if (ImGui.BeginMenu("File"))
            {
                if (ImGui.MenuItem("New Project")) OnNewProject?.Invoke();
                if (ImGui.MenuItem("Save Project")) OnSaveProject?.Invoke();
                ImGui.Separator();
                if (ImGui.MenuItem("New Scene")) OnNewScene?.Invoke();
                if (ImGui.MenuItem("Save Scene")) OnSaveScene?.Invoke();
                if (ImGui.MenuItem("Load Scene")) OnLoadScene?.Invoke();
                if (ImGui.MenuItem("Open Scene...")) OnOpenScene?.Invoke();
                if (ImGui.MenuItem("Import OBJ...")) OnImportObj?.Invoke();
                if (ImGui.MenuItem("Import glTF (.gltf)...")) OnImportGltf?.Invoke();
                if (ImGui.MenuItem("Import Texture (image)...")) OnImportTexture?.Invoke();
                if (ImGui.MenuItem("Import Skybox (folder)...")) OnImportSkybox?.Invoke();
                ImGui.Separator();
                if (ImGui.MenuItem("Exit")) OnExit?.Invoke();
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("Edit"))
            {
                bool canUndo = CanUndo?.Invoke() ?? false;
                bool canRedo = CanRedo?.Invoke() ?? false;
                if (ImGui.MenuItem("Undo", "Ctrl+Z", false, canUndo)) OnUndo?.Invoke();
                if (ImGui.MenuItem("Redo", "Ctrl+Y", false, canRedo)) OnRedo?.Invoke();
                ImGui.Separator();
                if (ImGui.MenuItem("Preferences...")) OnPreferences?.Invoke();
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("GameObject"))
            {
                if (ImGui.MenuItem("Create Empty")) OnCreateObject?.Invoke(null);
                ImGui.Separator();
                if (ImGui.MenuItem("Cube")) OnCreateObject?.Invoke("cube");
                if (ImGui.MenuItem("Sphere")) OnCreateObject?.Invoke("sphere");
                if (ImGui.MenuItem("Plane")) OnCreateObject?.Invoke("plane");
                if (ImGui.MenuItem("Cylinder")) OnCreateObject?.Invoke("cylinder");
                ImGui.Separator();
                if (ImGui.MenuItem("Delete Selected")) OnDeleteSelected?.Invoke();
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("Help"))
            {
                if (ImGui.MenuItem("About")) Logger.Info("GameEngine v0.1");
                ImGui.EndMenu();
            }
            ImGui.EndMenuBar();
        }
    }
}
