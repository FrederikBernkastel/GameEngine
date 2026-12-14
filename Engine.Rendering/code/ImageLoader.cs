using System.IO;

namespace Engine.Rendering;

/// <summary>Загрузка изображений по расширению (BMP/TGA/PNG). Без внешних зависимостей.</summary>
public static class ImageLoader
{
    public static TextureData? Load(string path)
    {
        if (!File.Exists(path))
            return null;

        var bytes = File.ReadAllBytes(path);
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".bmp" => BmpLoader.Parse(bytes),
            ".tga" => TgaLoader.Parse(bytes),
            ".png" => PngLoader.Parse(bytes),
            _ => null
        };
    }
}
