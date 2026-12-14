namespace Engine.Editor;

internal static class ImGuiFontLoader
{
    public static unsafe (ImFontPtr font16, ImFontPtr font20) LoadAll()
    {
        var io = ImGui.GetIO();

        var font16 = io.Fonts.AddFontFromFileTTF("C:\\Windows\\Fonts\\segoeui.ttf", 16f, null, io.Fonts.GetGlyphRangesCyrillic());

        string iconFontPath = SettingsManager.Current.IconFontPath;
        if (!string.IsNullOrEmpty(iconFontPath) && File.Exists(iconFontPath))
        {
            try
            {
                ushort[] ranges = { 0xf000, 0xf999, 0 };
                fixed (ushort* rangesPtr = ranges)
                {
                    var config = ImGuiNative.ImFontConfig_ImFontConfig();
                    config->MergeMode = 1;
                    config->PixelSnapH = 1;
                    config->GlyphMinAdvanceX = 16f;

                    io.Fonts.AddFontFromFileTTF(iconFontPath, 16f, config, (IntPtr)rangesPtr);
                    ImGuiNative.ImFontConfig_destroy(config);
                }
                Logger.Info($"Icon font merged into default successfully from: {iconFontPath}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to load icon font: {ex.Message}");
            }
        }

        var font20 = io.Fonts.AddFontFromFileTTF("C:\\Windows\\Fonts\\segoeui.ttf", 20f, null, io.Fonts.GetGlyphRangesCyrillic());

        return (font16, font20);
    }
}
