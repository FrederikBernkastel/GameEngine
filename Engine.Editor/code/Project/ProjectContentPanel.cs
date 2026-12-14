using System.IO;

namespace Engine.Editor;

public class ProjectContentPanel
{
    private readonly FileSystemService _fs;
    public Action<string>? OnFileSelected { get; set; }

    public ProjectContentPanel(FileSystemService fs) => _fs = fs;

    public void Draw()
    {
        ImGui.BeginChild("ContentPanel", new System.Numerics.Vector2(0, 0), ImGuiChildFlags.Border);

        ImGui.TextDisabled(_fs.CurrentPath.Replace(_fs.RootPath, "Project").Replace('\\', '/'));

        if (ImGui.Button("Up"))
        {
            var parent = Directory.GetParent(_fs.CurrentPath);
            if (parent != null && parent.FullName.StartsWith(_fs.RootPath))
                _fs.CurrentPath = parent.FullName;
        }
        ImGui.SameLine();
        if (ImGui.Button("Refresh")) { }
        ImGui.Separator();

        foreach (var dir in _fs.GetDirectories(_fs.CurrentPath))
        {
            ImGui.PushID(dir);
            if (ImGui.Selectable($"{ProjectBrowser.IconFolder} {Path.GetFileName(dir)}")) { }
            if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)) _fs.CurrentPath = dir;
            ImGui.PopID();
        }

        foreach (var file in _fs.GetFiles(_fs.CurrentPath))
        {
            ImGui.PushID(file);
            if (ImGui.Selectable($"{ProjectBrowser.IconFile} {Path.GetFileName(file)}")) OnFileSelected?.Invoke(file);
            ImGui.PopID();
        }

        ImGui.EndChild();
    }
}
