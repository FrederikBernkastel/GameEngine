namespace Engine.Editor;

public class InspectorPanel
{
    public void Draw()
    {
        ImGui.Begin("Inspector");
        ImGui.Text("Nothing to inspect.");
        ImGui.TextDisabled("(No object selected)");
        ImGui.End();
    }
}
