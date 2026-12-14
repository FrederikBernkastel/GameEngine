namespace Engine.Rendering;

/// <summary>
/// Рендер мешей. Матрицы передаются раздельно (world + view*proj).
/// Кадровые константы (свет, камера) задаются один раз за кадр через <see cref="SetFrameConstants"/>.
/// </summary>
public interface IMeshRenderer : IDisposable
{
    bool Wireframe { get; set; }

    ITexture CreateTexture(TextureData textureData);

    void DrawSky(IRenderTarget target);

    ICubemap CreateCubemap(SkyboxData data);
    void DrawSkybox(IRenderTarget target, ICubemap cubemap);

    void BeginShadowPass(Matrix4x4 lightViewProjection);
    void DrawShadow(IMesh mesh, Matrix4x4 world);
    void EndShadowPass();

    IMesh CreateMesh(MeshData meshData, MeshTopology topology = MeshTopology.TriangleList);

    void SetFrameConstants(FrameConstants frame);

    void Draw(IRenderTarget target, IMesh mesh, Matrix4x4 world, Matrix4x4 viewProjection, Material material);
}
