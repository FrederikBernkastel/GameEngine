using System.IO;
using System.Numerics;

namespace Engine.Editor;

public class PreferencesWindow
{
    public bool IsOpen { get; set; }

    private readonly ToastManager _toasts;
    private readonly FilePicker _filePicker = new();
    private Action<string>? _pendingFileAction;

    public PreferencesWindow(ToastManager toasts)
    {
        _toasts = toasts;
    }

    public void Draw(IImGuiLayer imgui)
    {
        if (!IsOpen) return;

        _filePicker.Draw(path =>
        {
            _pendingFileAction?.Invoke(path);
            _pendingFileAction = null;
            _toasts.Show($"Selected: {Path.GetFileName(path)}", LogLevel.Info);
        });

        // Локальная переменная для обхода CS0206 (ref на свойство запрещён)
        bool isOpen = IsOpen;

        ImGui.SetNextWindowSize(new Vector2(600, 500), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Preferences", ref isOpen))
        {
            if (ImGui.BeginTabBar("PrefTabs"))
            {
                DrawAppearanceTab(imgui);
                DrawConsoleTab();
                DrawEditorTab(imgui);
                DrawFontsTab();

                ImGui.EndTabBar();
            }

            ImGui.Separator();
            if (ImGui.Button("Save Settings"))
            {
                SettingsManager.Save();
                _toasts.Show("Settings saved", LogLevel.Info);
            }
            ImGui.SameLine();
            if (ImGui.Button("Close")) isOpen = false;
        }
        ImGui.End();

        // Синхронизируем состояние обратно в свойство (чтобы окно закрывалось по крестику)
        IsOpen = isOpen;
    }

    private void DrawAppearanceTab(IImGuiLayer imgui)
    {
        if (ImGui.BeginTabItem("Appearance"))
        {
            bool isDark = SettingsManager.Current.IsDarkTheme;
            if (ImGui.Checkbox("Dark Theme (Preset)", ref isDark))
            {
                SettingsManager.Current.IsDarkTheme = isDark;
                imgui.ApplyTheme(isDark);
            }

            ImGui.Separator();
            ImGui.Text("Advanced Theme Editor");

            bool useCustom = SettingsManager.Current.UseCustomColors;
            if (ImGui.Checkbox("Override with Custom Colors", ref useCustom))
            {
                SettingsManager.Current.UseCustomColors = useCustom;
                if (useCustom) imgui.ApplyCustomColors(SettingsManager.Current.CustomColors);
                else
                {
                    imgui.ApplyTheme(SettingsManager.Current.IsDarkTheme);
                    imgui.ApplyStyle(SettingsManager.Current.WindowRounding, SettingsManager.Current.FrameRounding);
                }
            }

            if (SettingsManager.Current.UseCustomColors)
            {
                ImGui.BeginChild("ColorList", new Vector2(0, 250), ImGuiChildFlags.Border);
                var style = ImGui.GetStyle();

                foreach (ImGuiCol col in Enum.GetValues<ImGuiCol>())
                {
                    if (col == ImGuiCol.COUNT) continue;

                    string name = col.ToString();
                    Vector4 color = SettingsManager.Current.CustomColors.TryGetValue(name, out var saved)
                        ? saved : style.Colors[(int)col];

                    if (ImGui.ColorEdit4(name, ref color))
                    {
                        SettingsManager.Current.CustomColors[name] = color;
                        style.Colors[(int)col] = color;
                    }
                }
                ImGui.EndChild();

                if (ImGui.Button("Reset Custom Colors"))
                {
                    SettingsManager.Current.CustomColors.Clear();
                    SettingsManager.Current.UseCustomColors = false;
                    imgui.ApplyTheme(SettingsManager.Current.IsDarkTheme);
                    imgui.ApplyStyle(SettingsManager.Current.WindowRounding, SettingsManager.Current.FrameRounding);
                    _toasts.Show("Custom colors reset", LogLevel.Info);
                }
            }
            ImGui.EndTabItem();
        }
    }

    private void DrawConsoleTab()
    {
        if (ImGui.BeginTabItem("Console"))
        {
            bool showTimestamps = SettingsManager.Current.ShowConsoleTimestamps;
            if (ImGui.Checkbox("Show Timestamps", ref showTimestamps))
                SettingsManager.Current.ShowConsoleTimestamps = showTimestamps;

            bool autoScroll = SettingsManager.Current.AutoScrollConsole;
            if (ImGui.Checkbox("Auto-scroll", ref autoScroll))
                SettingsManager.Current.AutoScrollConsole = autoScroll;

            ImGui.EndTabItem();
        }
    }

    private void DrawEditorTab(IImGuiLayer imgui)
    {
        if (ImGui.BeginTabItem("Editor"))
        {
            bool saveLayout = SettingsManager.Current.SaveLayoutOnExit;
            if (ImGui.Checkbox("Save Layout on Exit", ref saveLayout))
            {
                SettingsManager.Current.SaveLayoutOnExit = saveLayout;
                imgui.SetLayoutSaving(saveLayout);
            }

            string projectName = SettingsManager.Current.ProjectName;
            if (ImGui.InputText("Project Name", ref projectName, 64))
                SettingsManager.Current.ProjectName = projectName;

            ImGui.EndTabItem();
        }
    }

    private void DrawFontsTab()
    {
        if (ImGui.BeginTabItem("Fonts"))
        {
            ImGui.Text("Icon Font (TTF)");
            ImGui.SetNextItemWidth(300);
            string fontPath = SettingsManager.Current.IconFontPath ?? string.Empty;
            var fontPathBytes = System.Text.Encoding.UTF8.GetBytes(fontPath + "\0");
            if (ImGui.InputText("##FontPath", fontPathBytes, (uint)fontPathBytes.Length))
            {
                int nullIdx = Array.IndexOf(fontPathBytes, (byte)0);
                if (nullIdx < 0) nullIdx = fontPathBytes.Length;
                SettingsManager.Current.IconFontPath = System.Text.Encoding.UTF8.GetString(fontPathBytes, 0, nullIdx);
            }
            ImGui.SameLine();
            if (ImGui.Button("Browse..."))
            {
                _pendingFileAction = (selectedPath) =>
                {
                    SettingsManager.Current.IconFontPath = selectedPath;
                };
                _filePicker.AllowedExtensions = new[] { ".ttf" };
                _filePicker.Open();
            }

            ImGui.TextDisabled("Requires restart to apply new font.");
            ImGui.EndTabItem();
        }
    }
}
