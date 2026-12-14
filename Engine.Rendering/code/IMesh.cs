namespace Engine.Rendering;

/// <summary>
/// GPU-ресурс меша. Создаётся рендерером через <see cref="IMeshRenderer.CreateMesh"/>.
/// </summary>
public interface IMesh : IDisposable
{
    int VertexCount { get; }
    int IndexCount { get; }
    MeshTopology Topology { get; }
}
