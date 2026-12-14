using System.IO;

namespace Engine.Editor;

public class RenameAssetModal
{
    private string? _targetPath;
    private readonly byte[] _buffer = new byte[512];

    public void Open(string path)
    {
        _targetPath = path;
        Array.Clear(_buffer, 0, _buffer.Length);
        var bytes = System.Text.Encoding.UTF8.GetBytes(Path.GetFileName(path));
        Array.Copy(bytes, _buffer, Math.Min(bytes.Length, _buffer.Length - 1));
        ImGui.OpenPopup("Rename Asset");
    }

    public void Draw()
    {
        bool isOpen = true;
        if (ImGui.BeginPopupModal("Rename Asset", ref isOpen, ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_targetPath != null)
            {
                ImGui.Text($"Renaming: {Path.GetFileName(_targetPath)}");
                ImGui.InputText("##NewName", _buffer, (uint)_buffer.Length);

                if (ImGui.Button("Rename", new System.Numerics.Vector2(120, 0)))
                {
                    int nullIdx = Array.IndexOf(_buffer, (byte)0);
                    if (nullIdx < 0) nullIdx = _buffer.Length;
                    string newName = System.Text.Encoding.UTF8.GetString(_buffer, 0, nullIdx);
                    if (!string.IsNullOrWhiteSpace(newName))
                    {
                        try { new FileSystemService(Directory.GetCurrentDirectory()).Rename(_targetPath, newName); }
                        catch (Exception ex) { Logger.Error($"Rename failed: {ex.Message}"); }
                    }
                    ImGui.CloseCurrentPopup();
                }
                ImGui.SameLine();
                if (ImGui.Button("Cancel", new System.Numerics.Vector2(120, 0))) ImGui.CloseCurrentPopup();
            }
            ImGui.EndPopup();
        }
    }
}
