using System.IO;
using System.Numerics;

namespace Engine.Editor;

public class ProjectBrowser
{
    public const string IconFolder = "\uf07b";
    public const string IconFile = "\uf15b";

    private readonly FileSystemService _fs;
    private readonly ProjectTreePanel _treePanel;
    private readonly ProjectContentPanel _contentPanel;
    private readonly ProjectSearchPanel _searchPanel;
    private readonly RenameAssetModal _renameModal = new();
    private readonly DeleteAssetModal _deleteModal = new();

    private string _searchFilter = string.Empty;

    public ProjectBrowser(string rootPath)
    {
        _fs = new FileSystemService(rootPath);
        _treePanel = new ProjectTreePanel(_fs);
        _contentPanel = new ProjectContentPanel(_fs);
        _searchPanel = new ProjectSearchPanel(_fs);

        _contentPanel.OnFileSelected = HandleFileSelected;
        _searchPanel.OnFileSelected = HandleFileSelected;
    }

    private void HandleFileSelected(string file) => Logger.Info($"Selected file: {file}");

    public void Draw(IImGuiLayer imgui)
    {
        ImGui.Begin("Project");

        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputTextWithHint("##Search", "Search assets...", ref _searchFilter, 100)) { }
        ImGui.Separator();

        if (string.IsNullOrEmpty(_searchFilter))
        {
            _treePanel.Draw();
            ImGui.SameLine();
            _contentPanel.Draw();
        }
        else
        {
            _searchPanel.Draw(_searchFilter);
        }

        ImGui.End();

        // Контекстные меню и модалки
        if (ImGui.BeginPopupContextItem("ItemContext"))
        {
            // Обработка правого клика перенесена внутрь панелей,
            // здесь только модалки для простоты.
        }

        _renameModal.Draw();
        _deleteModal.Draw();
    }
}
