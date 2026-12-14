namespace Engine.Rendering;

/// <summary>
/// GPU-ресурс текстуры. Создаётся рендерером через <see cref="IMeshRenderer.CreateTexture"/>.
/// </summary>
public interface ITexture : IDisposable
{
    int Width { get; }
    int Height { get; }
}
