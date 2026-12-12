namespace Engine.Editor;

public class EditorMenuBar
{
    public Action? OnNewProject { get; set; }
    public Action? OnSaveProject { get; set; }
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
                if (ImGui.MenuItem("Exit")) OnExit?.Invoke();
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("Edit"))
            {
                if (ImGui.MenuItem("Preferences...")) OnPreferences?.Invoke();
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
