using System.Runtime.InteropServices;

namespace Engine.Editor;

public sealed class D3D11ImGuiLayer : IImGuiLayer
{
    private ID3D11Device _device = null!;
    private ID3D11DeviceContext _context = null!;
    private D3D11ImGuiResources _resources = null!;
    private ImGuiRenderer _renderer = null!;
    private ImGuiLayoutManager _layout = null!;
    private bool _initialized;

    public unsafe void Initialize(nint hwnd, nint d3dDevice, nint d3dContext)
    {
        Marshal.AddRef(d3dDevice);
        Marshal.AddRef(d3dContext);

        _device = new ID3D11Device(d3dDevice);
        _context = new ID3D11DeviceContext(d3dContext);

        ImGuiContextBootstrapper.Setup();
        var (font16, font20) = ImGuiFontLoader.LoadAll();

        _resources = new D3D11ImGuiResources();
        _resources.Create(_device);

        _renderer = new ImGuiRenderer(_device, _context, _resources, font20);
        _layout = new ImGuiLayoutManager();

        _initialized = true;
    }

    public void NewFrame(float deltaTime) => _renderer.NewFrame(deltaTime);
    public void Render() => _renderer.Render();
    public void Resize(int width, int height) => ImGui.GetIO().DisplaySize = new System.Numerics.Vector2(width, height);
    public void ShowDemoWindow() => ImGui.ShowDemoWindow();
    public void PushLargeFont() => _renderer.PushLargeFont();
    public void PopFont() => ImGui.PopFont();

    public void ApplyTheme(bool isDark) => ImGuiStyleManager.ApplyTheme(isDark);
    public void ApplyStyle(float windowRounding, float frameRounding) => ImGuiStyleManager.ApplyStyle(windowRounding, frameRounding);
    public void ApplyCustomColors(Dictionary<string, System.Numerics.Vector4> colors) => ImGuiStyleManager.ApplyCustomColors(colors);
    public void SetLayoutSaving(bool enable) => _layout.SetLayoutSaving(enable);

    public void Dispose()
    {
        if (!_initialized) return;
        _renderer?.Dispose();
        _layout?.Dispose();
        _resources?.Dispose();
        _device?.Dispose();
        _context?.Dispose();
        ImGui.DestroyContext();
        _initialized = false;
    }
}
