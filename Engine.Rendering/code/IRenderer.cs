using System.Numerics;

namespace Engine.Rendering;

public interface IRenderer : IDisposable
{
    string Name { get; }
    nint NativeDevice { get; }
    nint NativeContext { get; }

    /// <summary>Цвет очистки вьюпорта (фон сцены).</summary>
    Vector4 ClearColor { get; set; }

    void Initialize(nint hwnd, int width, int height);
    void Resize(int width, int height);

    IRenderTarget CreateRenderTarget(int width, int height, int sampleCount = 1);
    void SetRenderTarget(IRenderTarget? target);

    void BeginFrame();
    void EndFrame(bool vsync);
}
