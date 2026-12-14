namespace Engine.Platform.Sdl;

public sealed class Win32BorderlessWindow
{
    private readonly SdlWindow _window;
    public bool IsMaximized { get; private set; }

    public Win32BorderlessWindow(SdlWindow window) => _window = window;

    public void ToggleMaximize()
    {
        if (IsMaximized) { SDL.RestoreWindow(_window.Handle); IsMaximized = false; }
        else { SDL.MaximizeWindow(_window.Handle); IsMaximized = true; }
    }

    public void DragWindow()
    {
        if (IsMaximized) ToggleMaximize();
        Win32Helper.DragWindow(_window.Hwnd);
    }

    public void HandleResize()
    {
        if (IsMaximized) return;

        var io = ImGui.GetIO();
        var mouse = io.MousePos;
        var size = io.DisplaySize;
        float border = 8.0f;

        if (mouse.X < 0 || mouse.X > size.X || mouse.Y < 0 || mouse.Y > size.Y)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Arrow);
            return;
        }

        int ht = 0;
        ImGuiMouseCursor cursor = ImGuiMouseCursor.Arrow;

        if (mouse.X < border)
        {
            if (mouse.Y < border) { ht = Win32Helper.HTTOPLEFT; cursor = ImGuiMouseCursor.ResizeNWSE; }
            else if (mouse.Y > size.Y - border) { ht = Win32Helper.HTBOTTOMLEFT; cursor = ImGuiMouseCursor.ResizeNESW; }
            else { ht = Win32Helper.HTLEFT; cursor = ImGuiMouseCursor.ResizeEW; }
        }
        else if (mouse.X > size.X - border)
        {
            if (mouse.Y < border) { ht = Win32Helper.HTTOPRIGHT; cursor = ImGuiMouseCursor.ResizeNESW; }
            else if (mouse.Y > size.Y - border) { ht = Win32Helper.HTBOTTOMRIGHT; cursor = ImGuiMouseCursor.ResizeNWSE; }
            else { ht = Win32Helper.HTRIGHT; cursor = ImGuiMouseCursor.ResizeEW; }
        }
        else if (mouse.Y < border) { ht = Win32Helper.HTTOP; cursor = ImGuiMouseCursor.ResizeNS; }
        else if (mouse.Y > size.Y - border) { ht = Win32Helper.HTBOTTOM; cursor = ImGuiMouseCursor.ResizeNS; }

        if (ht != 0)
        {
            ImGui.SetMouseCursor(cursor);
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left)) Win32Helper.StartResize(_window.Hwnd, ht);
        }
        else ImGui.SetMouseCursor(ImGuiMouseCursor.Arrow);
    }
}
