namespace Engine.Rendering;

public interface IRenderTarget : IDisposable
{
    // Указатель на Shader Resource View (SRV), который нужен ImGui для отрисовки
    nint NativeShaderResourceView { get; }
    int Width { get; }
    int Height { get; }
    void Resize(int width, int height);
}
