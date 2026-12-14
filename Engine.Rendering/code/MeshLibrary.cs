namespace Engine.Rendering;

/// <summary>
/// Встроенная библиотека мешей: сопоставляет строковый MeshId (из MeshRendererComponent)
/// с данными меша. Позже сюда добавятся загружаемые ассеты (glTF/obj).
/// </summary>
public static class MeshLibrary
{
    private static readonly Dictionary<string, MeshData> Meshes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cube"] = MeshPrimitives.Cube(),
        ["sphere"] = MeshPrimitives.Sphere(1f, 24, 24),
        ["plane"] = MeshPrimitives.Plane(1, 1, 10f, 10f),
        ["cylinder"] = MeshPrimitives.Cylinder(1f, 2f, 24)
    };

    public static MeshData? Get(string meshId)
        => !string.IsNullOrEmpty(meshId) && Meshes.TryGetValue(meshId, out var data) ? data : null;

    public static bool Contains(string meshId) => !string.IsNullOrEmpty(meshId) && Meshes.ContainsKey(meshId);

    /// <summary>Регистрирует импортированный меш (например, из OBJ) под указанным id.</summary>
    public static void Register(string meshId, MeshData data)
    {
        if (string.IsNullOrEmpty(meshId))
            throw new ArgumentException("meshId не может быть пустым.", nameof(meshId));
        Meshes[meshId] = data;
    }

    public static IEnumerable<string> Names => Meshes.Keys;
}
