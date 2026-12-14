namespace Engine.Rendering;

/// <summary>
/// Встроенная библиотека текстур: сопоставляет строковый TextureId (из MeshRendererComponent)
/// с данными текстуры. Позже сюда добавятся загружаемые файлы.
/// </summary>
public static class TextureLibrary
{
    private static readonly Dictionary<string, TextureData> Textures = new(StringComparer.OrdinalIgnoreCase)
    {
        ["white"] = TextureFactory.Solid(8, Vector4.One),
        ["checker"] = TextureFactory.Checkerboard(256, 16),
        ["checker-small"] = TextureFactory.Checkerboard(256, 4)
    };

    public static TextureData? Get(string textureId)
        => !string.IsNullOrEmpty(textureId) && Textures.TryGetValue(textureId, out var data) ? data : null;

    public static bool Contains(string textureId)
        => !string.IsNullOrEmpty(textureId) && Textures.ContainsKey(textureId);

    /// <summary>Регистрирует импортированную текстуру (например, из BMP) под указанным id.</summary>
    public static void Register(string textureId, TextureData data)
    {
        if (string.IsNullOrEmpty(textureId))
            throw new ArgumentException("textureId не может быть пустым.", nameof(textureId));
        Textures[textureId] = data;
    }

    public static IEnumerable<string> Names => Textures.Keys;
}
