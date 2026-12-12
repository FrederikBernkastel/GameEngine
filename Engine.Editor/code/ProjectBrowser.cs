using System.IO;
using System.Linq;
using System.Numerics;

namespace Engine.Editor;

public class ProjectBrowser
{
    public string RootPath { get; private set; }
    public string CurrentPath { get; private set; }
    public string? SelectedFile { get; private set; }

    private const string IconFolder = "\uf07b";
    private const string IconFile = "\uf15b";

    private string _searchFilter = string.Empty;
    private List<string> _searchResults = new();
    private bool _needsSearch = false;

    private string? _renamingPath;
    private readonly byte[] _renameBuffer = new byte[512];
    private string? _deletingPath;

    public ProjectBrowser(string rootPath)
    {
        RootPath = Path.GetFullPath(rootPath);
        CurrentPath = RootPath;
    }

    public void Draw(IImGuiLayer imgui)
    {
        ImGui.Begin("Project");

        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputTextWithHint("##Search", "Search assets...", ref _searchFilter, 100))
            _needsSearch = true;

        ImGui.Separator();

        if (string.IsNullOrEmpty(_searchFilter))
        {
            ImGui.BeginChild("TreePanel", new Vector2(200, 0), ImGuiChildFlags.Border);
            DrawDirectoryTree(RootPath, imgui);
            ImGui.EndChild();
            ImGui.SameLine();
        }

        ImGui.BeginChild("ContentPanel", new Vector2(0, 0), ImGuiChildFlags.Border);

        if (!string.IsNullOrEmpty(_searchFilter))
            DrawSearchResults(imgui);
        else
            DrawDirectoryContents(CurrentPath, imgui);

        ImGui.EndChild();
        ImGui.End();

        DrawRenameModal();
        DrawDeleteModal();
    }

    private void DrawDirectoryTree(string path, IImGuiLayer imgui, int depth = 0)
    {
        if (depth > 10) return;

        try
        {
            var dirs = Directory.GetDirectories(path).OrderBy(d => d).ToArray();
            foreach (var dir in dirs)
            {
                string name = Path.GetFileName(dir);
                if (name.StartsWith(".") || name == "bin" || name == "obj") continue;

                bool isSelected = CurrentPath == dir;
                ImGuiTreeNodeFlags flags = ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.SpanAvailWidth;
                if (isSelected) flags |= ImGuiTreeNodeFlags.Selected;

                imgui.PushIconFont();
                ImGui.Text(IconFolder);
                imgui.PopFont();
                ImGui.SameLine();

                bool opened = ImGui.TreeNodeEx($"{name}##{dir}", flags);

                if (ImGui.IsItemClicked())
                {
                    CurrentPath = dir;
                    SelectedFile = null;
                }

                if (opened)
                {
                    DrawDirectoryTree(dir, imgui, depth + 1);
                    ImGui.TreePop();
                }
            }
        }
        catch { }
    }

    private void DrawDirectoryContents(string path, IImGuiLayer imgui)
    {
        ImGui.TextDisabled(path.Replace(RootPath, "Project").Replace('\\', '/'));

        if (ImGui.Button("Up"))
        {
            var parent = Directory.GetParent(path);
            if (parent != null && parent.FullName.StartsWith(RootPath))
                CurrentPath = parent.FullName;
        }
        ImGui.SameLine();
        if (ImGui.Button("Refresh")) { }

        ImGui.Separator();

        try
        {
            var dirs = Directory.GetDirectories(path).OrderBy(d => d).ToArray();
            foreach (var dir in dirs)
            {
                string name = Path.GetFileName(dir);
                if (name.StartsWith(".") || name == "bin" || name == "obj") continue;

                ImGui.PushID(dir);

                imgui.PushIconFont();
                ImGui.Text(IconFolder);
                imgui.PopFont();
                ImGui.SameLine();

                if (ImGui.Selectable(name)) SelectedFile = null;

                if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                {
                    CurrentPath = dir;
                    SelectedFile = null;
                }

                HandleContextMenu(dir);
                ImGui.PopID();
            }

            var files = Directory.GetFiles(path).OrderBy(f => f).ToArray();
            foreach (var file in files)
            {
                string name = Path.GetFileName(file);
                bool isSelected = SelectedFile == file;

                ImGui.PushID(file);

                imgui.PushIconFont();
                ImGui.Text(IconFile);
                imgui.PopFont();
                ImGui.SameLine();

                if (ImGui.Selectable(name, isSelected)) SelectedFile = file;

                if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                {
                    SelectedFile = file;
                    Logger.Info($"Opened file: {file}");
                }

                HandleContextMenu(file);
                ImGui.PopID();
            }
        }
        catch (Exception ex)
        {
            ImGui.TextColored(new Vector4(1, 0, 0, 1), $"Error: {ex.Message}");
        }
    }

    private void DrawSearchResults(IImGuiLayer imgui)
    {
        if (_needsSearch)
        {
            _searchResults.Clear();
            try
            {
                var files = Directory.GetFiles(RootPath, "*.*", SearchOption.AllDirectories);
                foreach (var f in files)
                    if (Path.GetFileName(f).Contains(_searchFilter, StringComparison.OrdinalIgnoreCase))
                        _searchResults.Add(f);
            }
            catch { }
            _needsSearch = false;
        }

        if (_searchResults.Count == 0) { ImGui.TextDisabled("No results found."); return; }

        foreach (var file in _searchResults)
        {
            string name = Path.GetFileName(file);
            string relativePath = file.Replace(RootPath, "").TrimStart('\\', '/');

            ImGui.PushID(file);

            imgui.PushIconFont();
            ImGui.Text(IconFile);
            imgui.PopFont();
            ImGui.SameLine();

            if (ImGui.Selectable(name)) SelectedFile = file;
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(relativePath);

            HandleContextMenu(file);
            ImGui.PopID();
        }
    }

    private void HandleContextMenu(string path)
    {
        if (ImGui.BeginPopupContextItem("ItemContext"))
        {
            if (ImGui.MenuItem("Rename"))
            {
                _renamingPath = path;
                string currentName = Path.GetFileName(path);
                Array.Clear(_renameBuffer, 0, _renameBuffer.Length);
                var bytes = System.Text.Encoding.UTF8.GetBytes(currentName);
                Array.Copy(bytes, _renameBuffer, Math.Min(bytes.Length, _renameBuffer.Length - 1));
                ImGui.OpenPopup("Rename Asset");
            }
            if (ImGui.MenuItem("Delete"))
            {
                _deletingPath = path;
                ImGui.OpenPopup("Delete Asset");
            }
            ImGui.EndPopup();
        }
    }

    private void DrawRenameModal()
    {
        bool isOpen = true;
        if (ImGui.BeginPopupModal("Rename Asset", ref isOpen, ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_renamingPath != null)
            {
                ImGui.Text($"Renaming: {Path.GetFileName(_renamingPath)}");
                ImGui.InputText("##NewName", _renameBuffer, (uint)_renameBuffer.Length);

                if (ImGui.Button("Rename", new Vector2(120, 0)))
                {
                    int nullIndex = Array.IndexOf(_renameBuffer, (byte)0);
                    if (nullIndex < 0) nullIndex = _renameBuffer.Length;
                    string newName = System.Text.Encoding.UTF8.GetString(_renameBuffer, 0, nullIndex);

                    if (!string.IsNullOrWhiteSpace(newName))
                    {
                        try
                        {
                            string parentDir = Path.GetDirectoryName(_renamingPath)!;
                            string newPath = Path.Combine(parentDir, newName);

                            if (Directory.Exists(_renamingPath)) Directory.Move(_renamingPath, newPath);
                            else File.Move(_renamingPath, newPath);
                            Logger.Info($"Renamed to {newName}");
                        }
                        catch (Exception ex) { Logger.Error($"Rename failed: {ex.Message}"); }
                    }
                    _renamingPath = null;
                    ImGui.CloseCurrentPopup();
                }
                ImGui.SameLine();
                if (ImGui.Button("Cancel", new Vector2(120, 0)))
                {
                    _renamingPath = null;
                    ImGui.CloseCurrentPopup();
                }
            }
            ImGui.EndPopup();
        }
    }

    private void DrawDeleteModal()
    {
        bool isOpen = true;
        if (ImGui.BeginPopupModal("Delete Asset", ref isOpen, ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_deletingPath != null)
            {
                ImGui.TextColored(new Vector4(1, 0.3f, 0.3f, 1), "Are you sure?");
                ImGui.Text($"Delete: {Path.GetFileName(_deletingPath)}?");

                if (ImGui.Button("Yes, Delete", new Vector2(120, 0)))
                {
                    try
                    {
                        if (Directory.Exists(_deletingPath)) Directory.Delete(_deletingPath, true);
                        else File.Delete(_deletingPath);
                        Logger.Info($"Deleted: {_deletingPath}");
                    }
                    catch (Exception ex) { Logger.Error($"Delete failed: {ex.Message}"); }
                    _deletingPath = null;
                    ImGui.CloseCurrentPopup();
                }
                ImGui.SameLine();
                if (ImGui.Button("Cancel", new Vector2(120, 0)))
                {
                    _deletingPath = null;
                    ImGui.CloseCurrentPopup();
                }
            }
            ImGui.EndPopup();
        }
    }
}
