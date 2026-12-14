namespace Engine.Rendering;

/// <summary>Данные текстуры (CPU): RGBA8, построчно, длиной <c>Width*Height*4</c>.</summary>
public sealed class TextureData
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }

    public TextureData(int width, int height, byte[] pixels)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Размеры текстуры должны быть > 0.");
        if (pixels.Length != width * height * 4)
            throw new ArgumentException("Длина Pixels должна быть width*height*4.", nameof(pixels));

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    /// <summary>Пиксель в [0,1] (для тестов/отладки). Координаты вне диапазона клампятся.</summary>
    public Vector4 GetPixel(int x, int y)
    {
        x = Math.Clamp(x, 0, Width - 1);
        y = Math.Clamp(y, 0, Height - 1);
        int i = (y * Width + x) * 4;
        return new Vector4(Pixels[i] / 255f, Pixels[i + 1] / 255f, Pixels[i + 2] / 255f, Pixels[i + 3] / 255f);
    }
}
