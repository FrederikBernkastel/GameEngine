namespace Engine.Rendering;

/// <summary>Процедурные текстуры (чистые функции — тестируемы без GPU).</summary>
public static class TextureFactory
{
    public static TextureData Solid(int size, Vector4 color)
    {
        size = Math.Max(1, size);
        var bytes = ToBytes(color);
        var pixels = new byte[size * size * 4];

        for (int i = 0; i < size * size; i++)
        {
            int offset = i * 4;
            pixels[offset] = bytes[0];
            pixels[offset + 1] = bytes[1];
            pixels[offset + 2] = bytes[2];
            pixels[offset + 3] = bytes[3];
        }

        return new TextureData(size, size, pixels);
    }

    public static TextureData Checkerboard(int size = 256, int cells = 8, Vector4? colorA = null, Vector4? colorB = null)
    {
        size = Math.Max(1, size);
        cells = Math.Max(1, cells);

        var a = ToBytes(colorA ?? new Vector4(0.22f, 0.22f, 0.25f, 1f));
        var b = ToBytes(colorB ?? new Vector4(0.80f, 0.80f, 0.82f, 1f));
        int cell = Math.Max(1, size / cells);

        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool even = ((x / cell) + (y / cell)) % 2 == 0;
                var c = even ? a : b;
                int offset = (y * size + x) * 4;
                pixels[offset] = c[0];
                pixels[offset + 1] = c[1];
                pixels[offset + 2] = c[2];
                pixels[offset + 3] = c[3];
            }
        }

        return new TextureData(size, size, pixels);
    }

    private static byte[] ToBytes(Vector4 color)
    {
        static byte Channel(float v) => (byte)(MathF.Max(0f, MathF.Min(1f, v)) * 255f + 0.5f);
        return new[] { Channel(color.X), Channel(color.Y), Channel(color.Z), Channel(color.W) };
    }
}
