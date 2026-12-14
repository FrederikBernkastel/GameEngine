namespace Sandbox;

public sealed class SandboxHost : IDisposable
{
    public IRenderer Renderer { get; }
    public IImGuiLayer ImGui { get; }
    public SdlWindow Window { get; }
    public SdlImGuiInput Input { get; }
    public EditorUI EditorUI { get; }
    public IRenderTarget ViewportTarget { get; }

    public SandboxHost()
    {
        Window = new SdlWindow();
        Window.Create("Game Engine Editor", 1280, 720);

        var d3dRenderer = new D3D11Renderer();
        Renderer = d3dRenderer;
        Renderer.Initialize(Window.Hwnd, Window.Width, Window.Height);

        ImGui = new D3D11ImGuiLayer();
        ImGui.Initialize(Window.Hwnd, Renderer.NativeDevice, Renderer.NativeContext);

        ImGui.ApplyTheme(SettingsManager.Current.IsDarkTheme);
        if (SettingsManager.Current.UseCustomColors)
            ImGui.ApplyCustomColors(SettingsManager.Current.CustomColors);

        ImGui.ApplyStyle(SettingsManager.Current.WindowRounding, SettingsManager.Current.FrameRounding);
        ImGui.SetLayoutSaving(SettingsManager.Current.SaveLayoutOnExit);
        ImGui.Resize(Window.Width, Window.Height);

        Input = new SdlImGuiInput();
        EditorUI = new EditorUI();

        ViewportTarget = Renderer.CreateRenderTarget(1280, 720, SettingsManager.Current.MSAASamples);
        EditorUI.ViewportPanel.RenderTarget = ViewportTarget;
    }

    public void Dispose()
    {
        // Освобождаем в правильном порядке: сначала то, что зависит от других
        ViewportTarget?.Dispose();
        ImGui?.Dispose();
        Renderer?.Dispose();
        Window?.Dispose();
    }
}
