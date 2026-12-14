using System.IO;

namespace Engine.Editor;

public class DeleteAssetModal
{
    private string? _targetPath;

    public void Open(string path)
    {
        _targetPath = path;
        ImGui.OpenPopup("Delete Asset");
    }

    public void Draw()
    {
        bool isOpen = true;
        if (ImGui.BeginPopupModal("Delete Asset", ref isOpen, ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_targetPath != null)
            {
                ImGui.TextColored(new System.Numerics.Vector4(1, 0.3f, 0.3f, 1), "Are you sure?");
                ImGui.Text($"Delete: {Path.GetFileName(_targetPath)}?");

                if (ImGui.Button("Yes, Delete", new System.Numerics.Vector2(120, 0)))
                {
                    try { new FileSystemService(Directory.GetCurrentDirectory()).Delete(_targetPath); }
                    catch (Exception ex) { Logger.Error($"Delete failed: {ex.Message}"); }
                    ImGui.CloseCurrentPopup();
                }
                ImGui.SameLine();
                if (ImGui.Button("Cancel", new System.Numerics.Vector2(120, 0))) ImGui.CloseCurrentPopup();
            }
            ImGui.EndPopup();
        }
    }
}
