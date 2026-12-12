using System.Numerics;

namespace Engine.Editor;

public class ConsolePanel
{
    private bool _showInfo = true;
    private bool _showWarning = true;
    private bool _showError = true;
    private string _searchText = string.Empty;

    public void Draw()
    {
        ImGui.Begin("Console");
        if (ImGui.Button("Clear")) Logger.Clear();
        ImGui.SameLine(); ImGui.Checkbox("Info", ref _showInfo);
        ImGui.SameLine(); ImGui.Checkbox("Warning", ref _showWarning);
        ImGui.SameLine(); ImGui.Checkbox("Error", ref _showError);

        bool autoScroll = SettingsManager.Current.AutoScrollConsole;
        if (ImGui.Checkbox("Auto-scroll", ref autoScroll))
            SettingsManager.Current.AutoScrollConsole = autoScroll;

        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##Search", "Search...", ref _searchText, 100);
        ImGui.Separator();

        ImGui.BeginChild("ScrollRegion", new Vector2(0, 0), ImGuiChildFlags.None, ImGuiWindowFlags.HorizontalScrollbar);

        foreach (var log in Logger.Logs)
        {
            if (log.Level == LogLevel.Info && !_showInfo) continue;
            if (log.Level == LogLevel.Warning && !_showWarning) continue;
            if (log.Level == LogLevel.Error && !_showError) continue;
            if (!string.IsNullOrEmpty(_searchText) && !log.Message.Contains(_searchText, StringComparison.OrdinalIgnoreCase)) continue;

            Vector4 color = log.Level switch
            {
                LogLevel.Info => new Vector4(0.8f, 0.8f, 0.8f, 1f),
                LogLevel.Warning => new Vector4(1.0f, 0.8f, 0.2f, 1f),
                LogLevel.Error => new Vector4(1.0f, 0.3f, 0.3f, 1f),
                _ => Vector4.One
            };

            string msg = SettingsManager.Current.ShowConsoleTimestamps
                ? $"[{log.Time:HH:mm:ss}] {log.Message}"
                : log.Message;

            ImGui.TextColored(color, msg);
        }

        if (SettingsManager.Current.AutoScrollConsole && ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 10)
        {
            ImGui.SetScrollHereY(1.0f);
        }

        ImGui.EndChild();
        ImGui.End();
    }
}
