namespace Sandbox;

public sealed class SdlImGuiInput
{
    private static readonly Dictionary<int, ImGuiKey> KeyMap = new()
    {
        { 8, ImGuiKey.Backspace }, { 9, ImGuiKey.Tab }, { 13, ImGuiKey.Enter }, { 27, ImGuiKey.Escape },
        { 46, ImGuiKey.Delete }, { 36, ImGuiKey.Home }, { 35, ImGuiKey.End }, { 1073741897, ImGuiKey.Insert },
        { 1073741899, ImGuiKey.PageUp }, { 1073741902, ImGuiKey.PageDown },
        { 1073741904, ImGuiKey.LeftArrow }, { 1073741903, ImGuiKey.RightArrow }, { 1073741906, ImGuiKey.UpArrow }, { 1073741905, ImGuiKey.DownArrow },

        // Модификаторы
        { 1073742048, ImGuiKey.ModCtrl }, { 1073742049, ImGuiKey.ModShift }, { 1073742050, ImGuiKey.ModAlt }, { 1073742051, ImGuiKey.ModSuper },

        // Цифры (ASCII)
        { 48, ImGuiKey._0 }, { 49, ImGuiKey._1 }, { 50, ImGuiKey._2 }, { 51, ImGuiKey._3 }, { 52, ImGuiKey._4 },
        { 53, ImGuiKey._5 }, { 54, ImGuiKey._6 }, { 55, ImGuiKey._7 }, { 56, ImGuiKey._8 }, { 57, ImGuiKey._9 },

        // Буквы A-Z (ASCII)
        { 65, ImGuiKey.A }, { 66, ImGuiKey.B }, { 67, ImGuiKey.C }, { 68, ImGuiKey.D }, { 69, ImGuiKey.E },
        { 70, ImGuiKey.F }, { 71, ImGuiKey.G }, { 72, ImGuiKey.H }, { 73, ImGuiKey.I }, { 74, ImGuiKey.J },
        { 75, ImGuiKey.K }, { 76, ImGuiKey.L }, { 77, ImGuiKey.M }, { 78, ImGuiKey.N }, { 79, ImGuiKey.O },
        { 80, ImGuiKey.P }, { 81, ImGuiKey.Q }, { 82, ImGuiKey.R }, { 83, ImGuiKey.S }, { 84, ImGuiKey.T },
        { 85, ImGuiKey.U }, { 86, ImGuiKey.V }, { 87, ImGuiKey.W }, { 88, ImGuiKey.X }, { 89, ImGuiKey.Y }, { 90, ImGuiKey.Z },

        // F1-F12
        { 1073741882, ImGuiKey.F1 }, { 1073741883, ImGuiKey.F2 }, { 1073741884, ImGuiKey.F3 }, { 1073741885, ImGuiKey.F4 },
        { 1073741886, ImGuiKey.F5 }, { 1073741887, ImGuiKey.F6 }, { 1073741888, ImGuiKey.F7 }, { 1073741889, ImGuiKey.F8 },
        { 1073741890, ImGuiKey.F9 }, { 1073741891, ImGuiKey.F10 }, { 1073741892, ImGuiKey.F11 }, { 1073741893, ImGuiKey.F12 },
    };

    public unsafe void Process(SDLEvent e)
    {
        var io = ImGui.GetIO();

        switch ((SDLEventType)e.Type)
        {
            case SDLEventType.WindowFocusGained: io.AddFocusEvent(true); break;
            case SDLEventType.WindowFocusLost: io.AddFocusEvent(false); break;
            case SDLEventType.MouseMotion: io.AddMousePosEvent(e.Motion.X, e.Motion.Y); break;
            case SDLEventType.MouseButtonDown:
            case SDLEventType.MouseButtonUp:
                bool down = (SDLEventType)e.Type == SDLEventType.MouseButtonDown;
                if (e.Button.Button == 1) io.AddMouseButtonEvent(0, down);
                if (e.Button.Button == 2) io.AddMouseButtonEvent(1, down);
                if (e.Button.Button == 3) io.AddMouseButtonEvent(2, down);
                break;
            case SDLEventType.MouseWheel: io.AddMouseWheelEvent(e.Wheel.X, e.Wheel.Y); break;
            case SDLEventType.TextInput: ImGuiNative.ImGuiIO_AddInputCharactersUTF8(io.NativePtr, e.Text.Text); break;
            case SDLEventType.KeyDown:
            case SDLEventType.KeyUp:
                bool keyDown = (SDLEventType)e.Type == SDLEventType.KeyDown;
                if (KeyMap.TryGetValue(e.Key.Key, out var imguiKey))
                    io.AddKeyEvent(imguiKey, keyDown);
                break;
        }
    }
}
