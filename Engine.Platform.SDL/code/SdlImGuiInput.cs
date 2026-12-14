namespace Engine.Platform.Sdl;

public sealed class SdlImGuiInput
{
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
            {
                bool down = (SDLEventType)e.Type == SDLEventType.MouseButtonDown;
                int imguiButton = SdlInputMapping.MouseButtonToImGui(e.Button.Button);
                if (imguiButton >= 0)
                    io.AddMouseButtonEvent(imguiButton, down);
                break;
            }
            case SDLEventType.MouseWheel: io.AddMouseWheelEvent(e.Wheel.X, e.Wheel.Y); break;
            case SDLEventType.TextInput: ImGuiNative.ImGuiIO_AddInputCharactersUTF8(io.NativePtr, e.Text.Text); break;
            case SDLEventType.KeyDown:
            case SDLEventType.KeyUp:
            {
                bool keyDown = (SDLEventType)e.Type == SDLEventType.KeyDown;
                if (SdlInputMapping.TryMapKey(e.Key.Key, out var imguiKey))
                    io.AddKeyEvent(imguiKey, keyDown);
                break;
            }
        }
    }
}
