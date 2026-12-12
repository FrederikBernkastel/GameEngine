using System.IO;
using System.Numerics;

namespace Engine.Editor;

public class FilePicker
{
    public bool IsOpen { get; private set; }
    public string CurrentPath { get; private set; } = Directory.GetCurrentDirectory();
    public string? SelectedFile { get; private set; }

    public string[] AllowedExtensions { get; set; } = Array.Empty<string>();

    public void Open()
    {
        IsOpen = true;
        SelectedFile = null;
    }

    public void Draw(Action<string> onFileSelected)
    {
        if (!IsOpen) return;

        bool isOpen = IsOpen;

        ImGui.SetNextWindowSize(new Vector2(600, 400), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("File Picker", ref isOpen))
        {
            IsOpen = isOpen;

            if (ImGui.Button("Up"))
            {
                try
                {
                    var parent = Directory.GetParent(CurrentPath);
                    if (parent != null) CurrentPath = parent.FullName;
                }
                catch { }
            }
            ImGui.SameLine();
            if (ImGui.Button("Refresh")) { }

            ImGui.SameLine();
            ImGui.TextDisabled(CurrentPath);

            ImGui.Separator();

            ImGui.BeginChild("FileList");

            try
            {
                foreach (var dir in Directory.GetDirectories(CurrentPath))
                {
                    string name = Path.GetFileName(dir);
                    if (ImGui.Selectable($"[Dir] {name}"))
                    {
                        CurrentPath = dir;
                    }
                    if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                    {
                        CurrentPath = dir;
                    }
                }

                foreach (var file in Directory.GetFiles(CurrentPath))
                {
                    if (AllowedExtensions.Length > 0)
                    {
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                        if (!AllowedExtensions.Contains(ext)) continue;
                    }

                    string name = Path.GetFileName(file);
                    if (ImGui.Selectable($"[File] {name}"))
                    {
                        SelectedFile = file;
                    }
                    if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                    {
                        SelectedFile = file;
                        onFileSelected(file);
                        IsOpen = false;
                    }
                }
            }
            catch (Exception ex)
            {
                ImGui.TextColored(new Vector4(1, 0, 0, 1), $"Access denied: {ex.Message}");
            }
            ImGui.EndChild();

            ImGui.Separator();

            if (SelectedFile != null)
            {
                ImGui.Text($"Selected: {Path.GetFileName(SelectedFile)}");
                if (ImGui.Button("Select"))
                {
                    onFileSelected(SelectedFile);
                    IsOpen = false;
                }
                ImGui.SameLine();
            }

            if (ImGui.Button("Cancel")) IsOpen = false;
        }
        else
        {
            IsOpen = isOpen;
        }

        ImGui.End();
    }
}
