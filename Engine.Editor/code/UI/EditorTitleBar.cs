using System.Numerics;

namespace Engine.Editor;

public class EditorTitleBar
{
    public Action? OnMinimize { get; set; }
    public Action? OnMaximize { get; set; }
    public Action? OnClose { get; set; }
    public Action? OnDragWindow { get; set; }

    private const string IconCube = "\uf1b2";
    private const string IconMinimize = "\uf068";
    private const string IconMaximize = "\uf065";
    private const string IconRestore = "\uf066";
    private const string IconClose = "\uf00d";

    public void Draw(bool isMaximized, string projectName)
    {
        var viewport = ImGui.GetMainViewport();
        bool isFocused = !ImGui.GetIO().AppFocusLost;
        var style = ImGui.GetStyle();

        Vector4 bgColor = isFocused ? style.Colors[(int)ImGuiCol.TitleBgActive] : style.Colors[(int)ImGuiCol.TitleBg];
        Vector4 textColor = isFocused ? new Vector4(1.0f, 1.0f, 1.0f, 1.0f) : new Vector4(0.6f, 0.6f, 0.6f, 1.0f);

        ImGui.SetNextWindowPos(viewport.WorkPos);
        ImGui.SetNextWindowSize(new Vector2(viewport.WorkSize.X, 30));
        ImGui.SetNextWindowViewport(viewport.ID);

        ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove |
                                 ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar |
                                 ImGuiWindowFlags.NoBringToFrontOnFocus;

        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10, 5));
        ImGui.PushStyleColor(ImGuiCol.WindowBg, bgColor);

        ImGui.Begin("CustomTitleBar", flags);

        ImGui.PushStyleColor(ImGuiCol.Text, textColor);
        ImGui.Text(IconCube);
        ImGui.SameLine();
        ImGui.Text($"{projectName} - Game Engine Editor");
        ImGui.PopStyleColor();

        // Обработка кликов по пустой области заголовка
        if (ImGui.IsWindowHovered() && !ImGui.IsAnyItemHovered())
        {
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left)) OnDragWindow?.Invoke();
            if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)) OnMaximize?.Invoke();
        }

        // Правый клик (системное меню)
        if (ImGui.BeginPopupContextWindow("TitleBarMenu"))
        {
            if (ImGui.MenuItem("Restore", isMaximized)) OnMaximize?.Invoke();
            if (ImGui.MenuItem("Minimize")) OnMinimize?.Invoke();
            if (ImGui.MenuItem("Maximize", !isMaximized)) OnMaximize?.Invoke();
            ImGui.Separator();
            if (ImGui.MenuItem("Close")) OnClose?.Invoke();
            ImGui.EndPopup();
        }

        // Кнопки управления окном (увеличен отступ справа до 20 пикселей)
        float btnWidth = 35;
        ImGui.SameLine(viewport.WorkSize.X - (btnWidth * 3) - 20);

        ImGui.PushStyleColor(ImGuiCol.Text, textColor);

        if (ImGui.Button(IconMinimize, new Vector2(btnWidth, 20))) OnMinimize?.Invoke();
        ImGui.SameLine(0, 4); // Небольшой зазор между кнопками

        string maxIcon = isMaximized ? IconRestore : IconMaximize;
        if (ImGui.Button(maxIcon, new Vector2(btnWidth, 20))) OnMaximize?.Invoke();
        ImGui.SameLine(0, 4);

        if (ImGui.Button(IconClose, new Vector2(btnWidth, 20))) OnClose?.Invoke();

        ImGui.PopStyleColor();

        ImGui.PopStyleColor(); // WindowBg
        ImGui.PopStyleVar(3);
        ImGui.End();
    }
}
