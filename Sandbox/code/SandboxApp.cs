using System.Numerics;

namespace Sandbox;

public sealed class SandboxApp : IDisposable
{
    private IRenderer? _renderer;
    private IImGuiLayer? _imgui;
    private SdlWindow? _window;
    private SdlImGuiInput? _input;
    private EditorUI? _editorUI;

    private D3D11CubeRenderer? _cubeRenderer;
    private IRenderTarget? _viewportTarget;

    private readonly Stopwatch _clock = new();
    private double _lastTime;
    private float _time = 0f;

    private bool _disposed;
    private bool _isMaximized = false;

    public void Run()
    {
        SettingsManager.Load();

        if (!SDL.Init((uint)(SDLInitFlags.Video | SDLInitFlags.Events)))
            throw new Exception($"SDL_Init failed: {SdlWindow.GetSdlError()}");

        _window = new SdlWindow();
        _window.Create("Game Engine Editor", 1280, 720);

        var d3dRenderer = new D3D11Renderer();
        _renderer = d3dRenderer;
        _renderer.Initialize(_window.Hwnd, _window.Width, _window.Height);

        _cubeRenderer = new D3D11CubeRenderer(d3dRenderer.Device, d3dRenderer.Context);

        _imgui = new D3D11ImGuiLayer();
        _imgui.Initialize(_window.Hwnd, _renderer.NativeDevice, _renderer.NativeContext);

        _imgui.ApplyTheme(SettingsManager.Current.IsDarkTheme);
        if (SettingsManager.Current.UseCustomColors)
            _imgui.ApplyCustomColors(SettingsManager.Current.CustomColors);

        _imgui.ApplyStyle(SettingsManager.Current.WindowRounding, SettingsManager.Current.FrameRounding);
        _imgui.SetLayoutSaving(SettingsManager.Current.SaveLayoutOnExit);
        _imgui.Resize(_window.Width, _window.Height);

        _input = new SdlImGuiInput();
        _editorUI = new EditorUI();

        _viewportTarget = _renderer.CreateRenderTarget(1280, 720);
        _editorUI.ViewportPanel.RenderTarget = _viewportTarget;

        _editorUI.OnMinimize = () => SDL.MinimizeWindow(_window.Handle);
        _editorUI.OnMaximize = () =>
        {
            if (_isMaximized) { SDL.RestoreWindow(_window.Handle); _isMaximized = false; }
            else { SDL.MaximizeWindow(_window.Handle); _isMaximized = true; }
        };
        _editorUI.OnClose = () => _editorUI.RequestExit();
        _editorUI.OnDragWindow = () =>
        {
            if (_isMaximized) { SDL.RestoreWindow(_window.Handle); _isMaximized = false; }
            Win32Helper.DragWindow(_window.Hwnd);
        };

        Console.WriteLine($"Renderer: {_renderer.Name}");

        _clock.Start();
        _lastTime = _clock.Elapsed.TotalSeconds;

        var running = true;
        SDLEvent e = default;
        while (running)
        {
            var dt = UpdateDeltaTime();
            _time += (float)dt;

            while (SDL.PollEvent(ref e))
            {
                if (!HandleSdlEvent(e)) _editorUI.RequestExit();
            }

            if (_editorUI.ShouldExit) running = false;
            _editorUI.IsMaximized = _isMaximized;

            // ==========================================
            // ШАГ 1: РЕНДЕР 3D-СЦЕНЫ В ТЕКСТУРУ
            // ==========================================
            if (_viewportTarget != null && _cubeRenderer != null)
            {
                var targetSize = _editorUI.ViewportPanel.CurrentSize;

                // Если пользователь изменил размер окна (потянул за границы), ресайзим текстуру
                if (targetSize.X > 1 && targetSize.Y > 1 &&
                   ((int)targetSize.X != _viewportTarget.Width || (int)targetSize.Y != _viewportTarget.Height))
                {
                    _viewportTarget.Resize((int)targetSize.X, (int)targetSize.Y);
                }

                _renderer.SetRenderTarget(_viewportTarget);
                _renderer.BeginFrame();

                // Матрицы камеры
                var world = Matrix4x4.CreateRotationY(_time) * Matrix4x4.CreateRotationX(_time * 0.5f);
                var eye = new Vector3(0, 0, -4f);
                var target = Vector3.Zero;
                var up = Vector3.UnitY;

                var zaxis = Vector3.Normalize(target - eye);
                var xaxis = Vector3.Normalize(Vector3.Cross(up, zaxis));
                var yaxis = Vector3.Cross(zaxis, xaxis);

                var view = Matrix4x4.Identity;
                view.M11 = xaxis.X; view.M12 = yaxis.X; view.M13 = zaxis.X;
                view.M21 = xaxis.Y; view.M22 = yaxis.Y; view.M23 = zaxis.Y;
                view.M31 = xaxis.Z; view.M32 = yaxis.Z; view.M33 = zaxis.Z;
                view.M41 = -Vector3.Dot(xaxis, eye);
                view.M42 = -Vector3.Dot(yaxis, eye);
                view.M43 = -Vector3.Dot(zaxis, eye);

                // ВОТ ЗДЕСЬ МЫ БЕРЕМ АКТУАЛЬНЫЙ РАЗМЕР ТЕКСТУРЫ, ЧТОБЫ ИЗБЕЖАТЬ ИСКАЖЕНИЙ
                float aspect = (float)_viewportTarget.Width / _viewportTarget.Height;
                float fov = MathF.PI / 4f;
                float near = 0.1f;
                float far = 100f;

                float yScale = 1.0f / MathF.Tan(fov * 0.5f);
                float xScale = yScale / aspect;
                float zRange = far / (far - near);

                var proj = Matrix4x4.Identity;
                proj.M11 = xScale;
                proj.M22 = yScale;
                proj.M33 = zRange;
                proj.M34 = 1.0f;
                proj.M43 = -near * zRange;
                proj.M44 = 0.0f;

                var mvp = world * view * proj;

                if (_viewportTarget is D3D11RenderTarget d3dTarget)
                {
                    _cubeRenderer.Draw(d3dTarget.Rtv, mvp, _viewportTarget.Width, _viewportTarget.Height);
                }

                _renderer.EndFrame(false);
            }

            // ==========================================
            // ШАГ 2: РЕНДЕР UI НА ЭКРАН
            // ==========================================
            _renderer.SetRenderTarget(null);
            _renderer.BeginFrame();

            _imgui.NewFrame(dt);

            HandleWindowResize();

            _editorUI.Draw(_imgui, dt);

            _imgui.Render();
            _renderer.EndFrame(vsync: true);
        }

        Dispose();
    }

    private void HandleWindowResize()
    {
        if (_isMaximized) return;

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
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                Win32Helper.StartResize(_window!.Hwnd, ht);
            }
        }
        else
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Arrow);
        }
    }

    private float UpdateDeltaTime()
    {
        double now = _clock.Elapsed.TotalSeconds;
        float dt = (float)(now - _lastTime);
        _lastTime = now;
        return dt > 0.1f ? 0.1f : dt;
    }

    private bool HandleSdlEvent(SDLEvent e)
    {
        var type = (SDLEventType)e.Type;
        if (type == SDLEventType.Quit || type == SDLEventType.Terminating) return false;

        if (type == SDLEventType.WindowRestored) _isMaximized = false;
        if (type == SDLEventType.WindowMaximized) _isMaximized = true;

        if (type == SDLEventType.WindowResized || type == SDLEventType.WindowPixelSizeChanged)
        {
            int w = e.Window.Data1;
            int h = e.Window.Data2;
            if (w > 0 && h > 0)
            {
                _window!.Resize(w, h);
                _renderer!.Resize(w, h);
                _imgui!.Resize(w, h);
            }
        }

        _input!.Process(e);
        return true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        SettingsManager.Save();

        _cubeRenderer?.Dispose();
        _viewportTarget?.Dispose();
        _editorUI = null;
        _input = null;
        _imgui?.Dispose();
        _renderer?.Dispose();
        _window?.Dispose();
        SDL.Quit();
    }
}
