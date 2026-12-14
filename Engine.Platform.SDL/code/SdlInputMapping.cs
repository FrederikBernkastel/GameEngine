namespace Engine.Platform.Sdl;

/// <summary>
/// Чистые преобразования кодов SDL3 в понятия ImGui.
/// Вынесено из <see cref="SdlImGuiInput"/>, чтобы покрывалось юнит-тестами без SDL-рантайма.
/// </summary>
public static class SdlInputMapping
{
    private static readonly Dictionary<int, ImGuiKey> KeyMap = new()
    {
        { 8, ImGuiKey.Backspace }, { 9, ImGuiKey.Tab }, { 13, ImGuiKey.Enter }, { 27, ImGuiKey.Escape },
        { 127, ImGuiKey.Delete }, { 1073741898, ImGuiKey.Home }, { 1073741901, ImGuiKey.End }, { 1073741897, ImGuiKey.Insert },
        { 1073741899, ImGuiKey.PageUp }, { 1073741902, ImGuiKey.PageDown },
        { 1073741904, ImGuiKey.LeftArrow }, { 1073741903, ImGuiKey.RightArrow }, { 1073741906, ImGuiKey.UpArrow }, { 1073741905, ImGuiKey.DownArrow },

        // Модификаторы
        { 1073742048, ImGuiKey.ModCtrl }, { 1073742049, ImGuiKey.ModShift }, { 1073742050, ImGuiKey.ModAlt }, { 1073742051, ImGuiKey.ModSuper },

        // Цифры (ASCII)
        { 48, ImGuiKey._0 }, { 49, ImGuiKey._1 }, { 50, ImGuiKey._2 }, { 51, ImGuiKey._3 }, { 52, ImGuiKey._4 },
        { 53, ImGuiKey._5 }, { 54, ImGuiKey._6 }, { 55, ImGuiKey._7 }, { 56, ImGuiKey._8 }, { 57, ImGuiKey._9 },

        // Буквы A-Z. SDL3 отдаёт строчные ASCII (97-122); заглавные оставлены для совместимости.
        { 65, ImGuiKey.A }, { 66, ImGuiKey.B }, { 67, ImGuiKey.C }, { 68, ImGuiKey.D }, { 69, ImGuiKey.E },
        { 70, ImGuiKey.F }, { 71, ImGuiKey.G }, { 72, ImGuiKey.H }, { 73, ImGuiKey.I }, { 74, ImGuiKey.J },
        { 75, ImGuiKey.K }, { 76, ImGuiKey.L }, { 77, ImGuiKey.M }, { 78, ImGuiKey.N }, { 79, ImGuiKey.O },
        { 80, ImGuiKey.P }, { 81, ImGuiKey.Q }, { 82, ImGuiKey.R }, { 83, ImGuiKey.S }, { 84, ImGuiKey.T },
        { 85, ImGuiKey.U }, { 86, ImGuiKey.V }, { 87, ImGuiKey.W }, { 88, ImGuiKey.X }, { 89, ImGuiKey.Y }, { 90, ImGuiKey.Z },
        { 97, ImGuiKey.A }, { 98, ImGuiKey.B }, { 99, ImGuiKey.C }, { 100, ImGuiKey.D }, { 101, ImGuiKey.E },
        { 102, ImGuiKey.F }, { 103, ImGuiKey.G }, { 104, ImGuiKey.H }, { 105, ImGuiKey.I }, { 106, ImGuiKey.J },
        { 107, ImGuiKey.K }, { 108, ImGuiKey.L }, { 109, ImGuiKey.M }, { 110, ImGuiKey.N }, { 111, ImGuiKey.O },
        { 112, ImGuiKey.P }, { 113, ImGuiKey.Q }, { 114, ImGuiKey.R }, { 115, ImGuiKey.S }, { 116, ImGuiKey.T },
        { 117, ImGuiKey.U }, { 118, ImGuiKey.V }, { 119, ImGuiKey.W }, { 120, ImGuiKey.X }, { 121, ImGuiKey.Y }, { 122, ImGuiKey.Z },

        // F1-F12
        { 1073741882, ImGuiKey.F1 }, { 1073741883, ImGuiKey.F2 }, { 1073741884, ImGuiKey.F3 }, { 1073741885, ImGuiKey.F4 },
        { 1073741886, ImGuiKey.F5 }, { 1073741887, ImGuiKey.F6 }, { 1073741888, ImGuiKey.F7 }, { 1073741889, ImGuiKey.F8 },
        { 1073741890, ImGuiKey.F9 }, { 1073741891, ImGuiKey.F10 }, { 1073741892, ImGuiKey.F11 }, { 1073741893, ImGuiKey.F12 },
    };

    /// <summary>SDL (1=Left, 2=Middle, 3=Right) → индекс кнопки ImGui (0=Left, 1=Right, 2=Middle). -1 если неизвестно.</summary>
    public static int MouseButtonToImGui(int sdlButton) => sdlButton switch
    {
        1 => 0, // left
        2 => 2, // middle
        3 => 1, // right
        _ => -1
    };

    public static bool TryMapKey(int sdlKeycode, out ImGuiKey key) => KeyMap.TryGetValue(sdlKeycode, out key);
}
