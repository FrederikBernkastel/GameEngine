namespace Engine.Rendering;

/// <summary>
/// Данные меша на стороне CPU (вершины + индексы). GPU-ресурс создаётся через <see cref="IMeshRenderer.CreateMesh"/>.
/// </summary>
public sealed class MeshData
{
    private Bounds? _bounds;

    public Vertex[] Vertices { get; }
    public uint[] Indices { get; }

    public MeshData(Vertex[] vertices, uint[] indices)
    {
        Vertices = vertices;
        Indices = indices;
    }

    /// <summary>Локальный AABB меша (вычисляется лениво).</summary>
    public Bounds MeshBounds => _bounds ??= Bounds.FromVertices(Vertices);
}
