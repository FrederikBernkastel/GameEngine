using System.Numerics;

namespace Engine.Editor;

public class StatusBar
{
    private string _message = "Ready";
    private string _stats = string.Empty;
    public void SetMessage(string message) => _message = message;
    public void SetStats(string stats) => _stats = stats;

    public void Draw()
    {
        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(new Vector2(viewport.WorkPos.X, viewport.WorkPos.Y + viewport.WorkSize.Y - 25));
        ImGui.SetNextWindowSize(new Vector2(viewport.WorkSize.X, 25));
        ImGui.SetNextWindowViewport(viewport.ID);

        ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                 ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar |
                                 ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoDocking;

        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10, 4));

        ImGui.Begin("StatusBar", flags);

        ImGui.Text("GameEngine v0.1.0");
        ImGui.SameLine(); ImGui.TextDisabled("|"); ImGui.SameLine();
        ImGui.Text(_message);
        if (_stats.Length > 0)
        {
            ImGui.SameLine(); ImGui.TextDisabled("|"); ImGui.SameLine();
            ImGui.TextDisabled(_stats);
        }

        string themeStr = SettingsManager.Current.UseCustomColors ? "Custom" : (SettingsManager.Current.IsDarkTheme ? "Dark" : "Light");
        float textWidth = ImGui.CalcTextSize(themeStr).X;
        ImGui.SameLine(ImGui.GetWindowWidth() - textWidth - 10);
        ImGui.TextDisabled(themeStr);

        ImGui.PopStyleVar(3);
        ImGui.End();
    }
}
