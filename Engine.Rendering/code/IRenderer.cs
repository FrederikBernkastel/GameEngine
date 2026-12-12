using System.Numerics;

namespace Engine.Rendering;

public interface IRenderer : IDisposable
{
    string Name { get; }
    nint NativeDevice { get; }
    nint NativeContext { get; }

    void Initialize(nint hwnd, int width, int height);
    void Resize(int width, int height);

    IRenderTarget CreateRenderTarget(int width, int height);
    void SetRenderTarget(IRenderTarget? target);

    void BeginFrame();
    void EndFrame(bool vsync);
}
