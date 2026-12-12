namespace Engine.Editor;

public interface IImGuiLayer : IDisposable
{
    void Initialize(nint hwnd, nint d3dDevice, nint d3dContext);
    void NewFrame(float deltaTime);
    void Render();
    void Resize(int width, int height);
    void ShowDemoWindow();
    void PushLargeFont();
    void PushIconFont(); // Новый метод
    void PopFont();
    void ApplyTheme(bool isDark);
    void ApplyStyle(float windowRounding, float frameRounding);
    void ApplyCustomColors(Dictionary<string, System.Numerics.Vector4> colors);
    void SetLayoutSaving(bool enable);
}
