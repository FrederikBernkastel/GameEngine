namespace Engine.Platform.Sdl;

public sealed class SdlEventRouter
{
    private readonly SdlWindow _window;
    private readonly SdlImGuiInput _input;
    private readonly IRenderer _renderer;
    private readonly IImGuiLayer _imgui;
    private readonly Win32BorderlessWindow _borderless;

    public bool ShouldQuit { get; private set; }
    public bool IsMaximized => _borderless.IsMaximized;

    public SdlEventRouter(SdlWindow window, SdlImGuiInput input, IRenderer renderer, IImGuiLayer imgui, Win32BorderlessWindow borderless)
    {
        _window = window;
        _input = input;
        _renderer = renderer;
        _imgui = imgui;
        _borderless = borderless;
    }

    public void RequestExit() => ShouldQuit = true;

    public void ProcessEvents()
    {
        SDLEvent e = default;
        while (SDL.PollEvent(ref e))
        {
            HandleEvent(e);
        }
    }

    private void HandleEvent(SDLEvent e)
    {
        var type = (SDLEventType)e.Type;

        if (type == SDLEventType.Quit || type == SDLEventType.Terminating)
        {
            RequestExit();
            return;
        }

        if (type == SDLEventType.WindowResized || type == SDLEventType.WindowPixelSizeChanged)
        {
            int w = e.Window.Data1;
            int h = e.Window.Data2;
            if (w > 0 && h > 0)
            {
                _window.Resize(w, h);
                _renderer.Resize(w, h);
                _imgui.Resize(w, h);
            }
        }

        _input.Process(e);
    }
}
