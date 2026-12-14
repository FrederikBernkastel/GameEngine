namespace Engine.Editor;

internal static class ImGuiStyleManager
{
    public static void ApplyTheme(bool isDark)
    {
        if (isDark) ImGui.StyleColorsDark();
        else ImGui.StyleColorsLight();
    }

    public static void ApplyStyle(float windowRounding, float frameRounding)
    {
        var style = ImGui.GetStyle();
        style.WindowRounding = windowRounding;
        style.FrameRounding = frameRounding;
    }

    public static void ApplyCustomColors(Dictionary<string, System.Numerics.Vector4> colors)
    {
        var style = ImGui.GetStyle();
        foreach (var kvp in colors)
            if (Enum.TryParse<ImGuiCol>(kvp.Key, out var col))
                style.Colors[(int)col] = kvp.Value;
    }
}
