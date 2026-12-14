namespace Sandbox;

public sealed class SandboxApp : IDisposable
{
    private readonly Stopwatch _clock = new();
    private double _lastTime;
    private float _time;

    private SandboxHost _host = null!;
    private SdlEventRouter _events = null!;
    private SandboxRenderer _renderer = null!;
    private Win32BorderlessWindow _borderless = null!;

    private bool _disposed;

    public void Run()
    {
        SettingsManager.Load();

        if (!SDL.Init((uint)(SDLInitFlags.Video | SDLInitFlags.Events)))
            throw new Exception($"SDL_Init failed: {SdlWindow.GetSdlError()}");

        _host = new SandboxHost();

        var d3dRenderer = (D3D11Renderer)_host.Renderer;
        var meshRenderer = new D3D11MeshRenderer(d3dRenderer.Device, d3dRenderer.Context);

        // Создаем SceneRenderer из Engine.Rendering, передавая ему рендерер мешей
        var sceneRenderer = new SceneRenderer(meshRenderer);

        _renderer = new SandboxRenderer(_host.Renderer, _host.ViewportTarget, sceneRenderer, _host.EditorUI);
        _borderless = new Win32BorderlessWindow(_host.Window);
        _events = new SdlEventRouter(_host.Window, _host.Input, _host.Renderer, _host.ImGui, _borderless);

        _host.EditorUI.WindowActions.OnMinimize = () => SDL.MinimizeWindow(_host.Window.Handle);
        _host.EditorUI.WindowActions.OnMaximize = _borderless.ToggleMaximize;
        _host.EditorUI.WindowActions.OnClose = () => _host.EditorUI.RequestExit();
        _host.EditorUI.WindowActions.OnDragWindow = _borderless.DragWindow;

        Console.WriteLine($"Renderer: {_host.Renderer.Name}");

        _clock.Start();
        _lastTime = _clock.Elapsed.TotalSeconds;

        var running = true;
        while (running)
        {
            var dt = UpdateDeltaTime();
            _time += dt;

            _events.ProcessEvents();

            if (_host.EditorUI.ShouldExit || _events.ShouldQuit) running = false;
            _host.EditorUI.IsMaximized = _events.IsMaximized;

            if (_host.EditorUI.Context.RequestedMSAASamples >= 0)
            {
                _renderer.SetMSAA(_host.EditorUI.Context.RequestedMSAASamples);
                _host.EditorUI.Context.ClearMSAARequest();
            }

            // Шаг 1: подготовить размер вьюпорта ДО построения UI —
            // чтобы SRV картинки не пересоздавался между её захватом и отрисовкой (иначе access violation).
            _renderer.Resize(_host.EditorUI.ViewportPanel.CurrentSize);

            // Шаг 2: UI — обновляет камеру, гизмо и выделение за ТЕКУЩИЙ кадр.
            _host.Renderer.SetRenderTarget(null);
            _host.Renderer.BeginFrame();

            _host.ImGui.NewFrame(dt);
            _borderless.HandleResize();
            _host.EditorUI.Draw(_host.ImGui, dt);

            // Шаг 3: 3D-рендер вьюпорта (без ресайза — SRV стабилен в этом кадре).
            _renderer.Render(_time);

            // Шаг 4: снова на backbuffer и отрисовка UI.
            _host.Renderer.SetRenderTarget(null);
            _host.Renderer.BeginFrame();

            _host.ImGui.Render();
            _host.Renderer.EndFrame(vsync: true);
        }

        Dispose();
    }

    private float UpdateDeltaTime()
    {
        double now = _clock.Elapsed.TotalSeconds;
        float dt = (float)(now - _lastTime);
        _lastTime = now;
        return dt > 0.1f ? 0.1f : dt;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _host?.EditorUI.PersistCamera();
        SettingsManager.Save();
        _renderer?.Dispose();
        _host?.Dispose();
        SDL.Quit();
    }
}
