namespace Engine.Editor;

internal sealed class SceneDto
{
    public List<GameObjectDto> Objects { get; set; } = new();
}

internal sealed class GameObjectDto
{
    public string Name { get; set; } = "Object";
    public bool Active { get; set; } = true;
    public int Parent { get; set; } = -1;
    public float[] Position { get; set; } = new float[3];
    public float[] Rotation { get; set; } = new float[3];
    public float[] Scale { get; set; } = new float[] { 1f, 1f, 1f };
    public MeshRendererDto? MeshRenderer { get; set; }
    public CameraDto? Camera { get; set; }
    public LightDto? Light { get; set; }

    /// <summary>Угловая скорость SpinComponent (рад/с), если компонент есть.</summary>
    public float[]? Spin { get; set; }
}

internal sealed class MeshRendererDto
{
    public string MeshId { get; set; } = string.Empty;
    public string MaterialId { get; set; } = string.Empty;
    public string TextureId { get; set; } = string.Empty;
    public bool Visible { get; set; } = true;
    public float[] Color { get; set; } = new float[] { 1f, 1f, 1f, 1f };
}

internal sealed class CameraDto
{
    public float Fov { get; set; } = 0.7853982f;
    public float Near { get; set; } = 0.1f;
    public float Far { get; set; } = 100f;
    public bool IsMain { get; set; }
}

internal sealed class LightDto
{
    public int Type { get; set; }
    public float[] Color { get; set; } = new float[] { 1f, 1f, 1f };
    public float Intensity { get; set; } = 1f;
}
