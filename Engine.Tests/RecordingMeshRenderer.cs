namespace Engine.Tests;

/// <summary>
/// Фейковый IMeshRenderer: фиксирует вызовы, чтобы тестировать SceneRenderer без GPU.
/// </summary>
internal sealed class RecordingMeshRenderer : IMeshRenderer
{
    public sealed class FakeMesh : IMesh
    {
        public int VertexCount { get; init; } = 1;
        public int IndexCount { get; init; } = 1;
        public MeshTopology Topology { get; init; } = MeshTopology.TriangleList;
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    public sealed class FakeTexture : ITexture
    {
        public int Width { get; init; } = 1;
        public int Height { get; init; } = 1;
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    public sealed record DrawCall(IMesh Mesh, Matrix4x4 World, Matrix4x4 ViewProjection, Vector4 Albedo, ITexture? Texture);

    public int CreateMeshCalls { get; private set; }
    public List<IMesh> CreatedMeshes { get; } = new();
    public List<ITexture> CreatedTextures { get; } = new();
    public List<DrawCall> Draws { get; } = new();
    public FrameConstants? LastFrame { get; private set; }
    public bool Wireframe { get; set; }
    public bool Disposed { get; private set; }

    public IMesh CreateMesh(MeshData meshData, MeshTopology topology = MeshTopology.TriangleList)
    {
        CreateMeshCalls++;
        var mesh = new FakeMesh { Topology = topology, VertexCount = meshData.Vertices.Length, IndexCount = meshData.Indices.Length };
        CreatedMeshes.Add(mesh);
        return mesh;
    }

    public ITexture CreateTexture(TextureData textureData)
    {
        var texture = new FakeTexture { Width = textureData.Width, Height = textureData.Height };
        CreatedTextures.Add(texture);
        return texture;
    }

    public int SkyDraws { get; private set; }

    public void DrawSky(IRenderTarget target) => SkyDraws++;

    public sealed class FakeCubemap : ICubemap
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    public List<ICubemap> CreatedCubemaps { get; } = new();
    public int SkyboxDraws { get; private set; }

    public ICubemap CreateCubemap(SkyboxData data)
    {
        var cubemap = new FakeCubemap();
        CreatedCubemaps.Add(cubemap);
        return cubemap;
    }

    public void DrawSkybox(IRenderTarget target, ICubemap cubemap) => SkyboxDraws++;

    public int ShadowDraws { get; private set; }
    public void BeginShadowPass(Matrix4x4 lightViewProjection) { }
    public void DrawShadow(IMesh mesh, Matrix4x4 world) => ShadowDraws++;
    public void EndShadowPass() { }

    public void SetFrameConstants(FrameConstants frame) => LastFrame = frame;

    public void Draw(IRenderTarget target, IMesh mesh, Matrix4x4 world, Matrix4x4 viewProjection, Material material)
        => Draws.Add(new DrawCall(mesh, world, viewProjection, material.Albedo, material.Texture));

    public void Dispose() => Disposed = true;
}
