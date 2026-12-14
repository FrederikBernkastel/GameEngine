using System.Runtime.InteropServices;

namespace Engine.Rendering.D3D11;

/// <summary>
/// GPU-буферы меша (immutable vertex/index buffers).
/// </summary>
internal sealed class D3D11Mesh : IMesh
{
    private readonly ID3D11Buffer _vertexBuffer;
    private readonly ID3D11Buffer _indexBuffer;
    private bool _disposed;

    public int VertexCount { get; }
    public int IndexCount { get; }
    public MeshTopology Topology { get; }

    internal ID3D11Buffer VertexBuffer => _vertexBuffer;
    internal ID3D11Buffer IndexBuffer => _indexBuffer;

    internal D3D11Mesh(ID3D11Device device, MeshData data, MeshTopology topology)
    {
        VertexCount = data.Vertices.Length;
        IndexCount = data.Indices.Length;
        Topology = topology;

        unsafe
        {
            fixed (Vertex* vPtr = data.Vertices)
                _vertexBuffer = device.CreateBuffer(
                    new BufferDescription((uint)(data.Vertices.Length * Marshal.SizeOf<Vertex>()), BindFlags.VertexBuffer, ResourceUsage.Immutable),
                    (nint)vPtr);

            fixed (uint* iPtr = data.Indices)
                _indexBuffer = device.CreateBuffer(
                    new BufferDescription((uint)(data.Indices.Length * sizeof(uint)), BindFlags.IndexBuffer, ResourceUsage.Immutable),
                    (nint)iPtr);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
    }
}
