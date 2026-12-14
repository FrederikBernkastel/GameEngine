using System.IO;

namespace Engine.Editor;

public class ProjectTreePanel
{
    private readonly FileSystemService _fs;

    public ProjectTreePanel(FileSystemService fs) => _fs = fs;

    public void Draw()
    {
        ImGui.BeginChild("TreePanel", new System.Numerics.Vector2(200, 0), ImGuiChildFlags.Border);
        DrawNode(_fs.RootPath);
        ImGui.EndChild();
    }

    private void DrawNode(string path, int depth = 0)
    {
        if (depth > 10) return;

        foreach (var dir in _fs.GetDirectories(path))
        {
            bool isSelected = _fs.CurrentPath == dir;
            ImGuiTreeNodeFlags flags = ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.SpanAvailWidth;
            if (isSelected) flags |= ImGuiTreeNodeFlags.Selected;

            bool opened = ImGui.TreeNodeEx($"{ProjectBrowser.IconFolder} {Path.GetFileName(dir)}##{dir}", flags);

            if (ImGui.IsItemClicked()) _fs.CurrentPath = dir;

            if (opened)
            {
                DrawNode(dir, depth + 1);
                ImGui.TreePop();
            }
        }
    }
}
