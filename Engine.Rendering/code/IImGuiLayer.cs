namespace Engine.Rendering;

/// <summary>
/// Абстракция слоя ImGui поверх графического API (D3D11).
/// Перенесена из Engine.Editor в Engine.Rendering, чтобы платформенный слой
/// (Engine.Platform.Sdl) мог зависеть только от Engine.Rendering.
/// </summary>
public interface IImGuiLayer : IDisposable
{
    void Initialize(nint hwnd, nint d3dDevice, nint d3dContext);
    void NewFrame(float deltaTime);
    void Render();
    void Resize(int width, int height);
    void ShowDemoWindow();
    void PushLargeFont();
    void PopFont();
    void ApplyTheme(bool isDark);
    void ApplyStyle(float windowRounding, float frameRounding);
    void ApplyCustomColors(Dictionary<string, System.Numerics.Vector4> colors);
    void SetLayoutSaving(bool enable);
}
