namespace Engine.Rendering;

/// <summary>
/// Материал поверхности. Пока — только базовый цвет; текстуры/шероховатость добавим позже.
/// </summary>
public sealed class Material
{
    public Vector4 Albedo { get; set; } = Vector4.One;

    /// <summary>Необязательная текстура (если null — сэмплируется белая, т.е. только albedo).</summary>
    public ITexture? Texture { get; set; }
}
