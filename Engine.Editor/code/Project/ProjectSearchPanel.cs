using System.IO;

namespace Engine.Editor;

public class ProjectSearchPanel
{
    private readonly FileSystemService _fs;
    public Action<string>? OnFileSelected { get; set; }

    public ProjectSearchPanel(FileSystemService fs) => _fs = fs;

    public void Draw(string query)
    {
        ImGui.BeginChild("ContentPanel", new System.Numerics.Vector2(0, 0), ImGuiChildFlags.Border);

        var results = _fs.SearchFiles(query);
        if (results.Length == 0) ImGui.TextDisabled("No results found.");

        foreach (var file in results)
        {
            ImGui.PushID(file);
            if (ImGui.Selectable($"{ProjectBrowser.IconFile} {Path.GetFileName(file)}")) OnFileSelected?.Invoke(file);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(file.Replace(_fs.RootPath, "").TrimStart('\\', '/'));
            ImGui.PopID();
        }

        ImGui.EndChild();
    }
}
