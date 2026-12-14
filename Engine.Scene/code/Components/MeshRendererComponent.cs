namespace Engine.SceneGraph;

/// <summary>
/// Ссылка на меш и материал по строковым идентификаторам ассетов.
/// GPU-ресурсы сцена не хранит — их поднимает рендер по этим id.
/// </summary>
public class MeshRendererComponent : Component
{
    public string MeshId { get; set; } = string.Empty;
    public string MaterialId { get; set; } = string.Empty;
    public string TextureId { get; set; } = string.Empty;
    public bool Visible { get; set; } = true;
    public Vector4 Color { get; set; } = Vector4.One;
}
