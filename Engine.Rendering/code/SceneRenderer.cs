using System.Numerics;

namespace Engine.Rendering;

/// <summary>
/// Рендер сцены: проходит по MeshRendererComponent, резолвит меш по MeshId через <see cref="MeshLibrary"/>
/// и рисует объекты, собирая кадровые константы из первого LightComponent. Камера задаётся снаружи.
/// </summary>
public sealed class SceneRenderer : IDisposable
{
    private readonly IMeshRenderer _meshRenderer;
    private readonly Dictionary<string, IMesh> _meshCache = new(StringComparer.OrdinalIgnoreCase);

    private readonly Material _drawMaterial = new();
    private readonly Material _gridMaterial = new() { Albedo = new Vector4(1f, 1f, 1f, 1f) };
    private readonly Vector4 _highlightColor = new(0.45f, 0.8f, 1f, 1f);
    private readonly Dictionary<string, ITexture> _textureCache = new(StringComparer.OrdinalIgnoreCase);
    private IMesh? _gridMesh;

    /// <summary>Число draw-вызовов за последний кадр.</summary>
    public int LastDrawCalls { get; private set; }

    /// <summary>Число треугольников за последний кадр (только TriangleList-меши).</summary>
    public int LastTriangles { get; private set; }

    public SceneRenderer(IMeshRenderer meshRenderer)
    {
        _meshRenderer = meshRenderer;
    }

    public bool SkyEnabled { get; set; }
    public bool SkyboxEnabled { get; set; }
    public string SkyboxId { get; set; } = "gradient";
    public Vector4 SkyTopColor { get; set; } = new Vector4(0.10f, 0.15f, 0.25f, 1f);
    public Vector4 SkyBottomColor { get; set; } = new Vector4(0.40f, 0.45f, 0.55f, 1f);
    public bool ShadowsEnabled { get; set; }

    private readonly Dictionary<string, ICubemap> _skyboxCache = new(StringComparer.OrdinalIgnoreCase);

    private Matrix4x4 _lightViewProj = Matrix4x4.Identity;

    /// <summary>Рендер карты теней (depth-only проход от источника света). Вызывать ДО основного прохода.</summary>
    public void RenderShadowMap(Scene scene)
    {
        Bounds? bounds = null;
        foreach (var gameObject in scene.GameObjects)
        {
            if (!gameObject.Active)
                continue;
            var renderer = gameObject.GetComponent<MeshRendererComponent>();
            if (renderer == null || !renderer.Visible)
                continue;
            var data = MeshLibrary.Get(renderer.MeshId);
            if (data == null)
                continue;

            var world = data.MeshBounds.Transform(gameObject.Transform.WorldMatrix);
            bounds = bounds == null ? world : Bounds.Union(bounds.Value, world);
        }

        var box = bounds ?? new Bounds(new Vector3(-5, -5, -5), new Vector3(5, 5, 5));
        var center = (box.Min + box.Max) * 0.5f;
        float radius = MathF.Max(1f, (box.Max - box.Min).Length() * 0.5f);
        _lightViewProj = ShadowMatrices.ComputeLightViewProjection(center, radius, LightDirection(scene));

        _meshRenderer.BeginShadowPass(_lightViewProj);
        foreach (var gameObject in scene.GameObjects)
        {
            if (!gameObject.Active)
                continue;
            var renderer = gameObject.GetComponent<MeshRendererComponent>();
            if (renderer == null || !renderer.Visible)
                continue;
            var mesh = ResolveMesh(renderer.MeshId);
            if (mesh == null)
                continue;
            _meshRenderer.DrawShadow(mesh, gameObject.Transform.WorldMatrix);
        }
        _meshRenderer.EndShadowPass();
    }

    private static Vector3 LightDirection(Scene scene)
    {
        foreach (var gameObject in scene.GameObjects)
        {
            if (gameObject.GetComponent<LightComponent>() == null)
                continue;
            var rotation = Quaternion.CreateFromYawPitchRoll(gameObject.Transform.Rotation.Y, gameObject.Transform.Rotation.X, gameObject.Transform.Rotation.Z);
            return Vector3.Normalize(Vector3.Transform(new Vector3(0f, -1f, 0f), rotation));
        }
        return new Vector3(0.4f, -1f, 0.3f);
    }

    public void Render(IRenderTarget target, Scene scene, Matrix4x4 view, Matrix4x4 projection, Vector3 cameraPosition, GameObject? selected, bool drawGrid, bool wireframe)
    {
        _meshRenderer.Wireframe = wireframe;

        var frame = BuildFrameConstants(scene, cameraPosition);
        frame.SkyTop = SkyTopColor;
        frame.SkyBottom = SkyBottomColor;
        frame.LightViewProj = _lightViewProj;
        frame.ShadowParams = ShadowsEnabled ? new Vector4(1f, 0.002f, 0f, 0f) : new Vector4(0f, 0f, 0f, 0f);
        var skyView = view;
        skyView.Translation = Vector3.Zero;
        frame.SkyViewProj = skyView * projection;
        _meshRenderer.SetFrameConstants(frame);

        LastDrawCalls = 0;
        LastTriangles = 0;

        var viewProj = view * projection;
        var frustum = Frustum.FromViewProjection(viewProj);

        if (SkyEnabled)
        {
            var cubemap = SkyboxEnabled ? ResolveSkybox(SkyboxId) : null;
            if (cubemap != null)
                _meshRenderer.DrawSkybox(target, cubemap);
            else
                _meshRenderer.DrawSky(target);

            LastDrawCalls++;
        }

        if (drawGrid)
        {
            _gridMesh ??= _meshRenderer.CreateMesh(MeshPrimitives.Grid(), MeshTopology.LineList);
            _meshRenderer.Draw(target, _gridMesh, Matrix4x4.Identity, viewProj, _gridMaterial);
            LastDrawCalls++;
        }

        foreach (var gameObject in scene.GameObjects)
        {
            if (!gameObject.Active)
                continue;

            var renderer = gameObject.GetComponent<MeshRendererComponent>();
            if (renderer == null || !renderer.Visible)
                continue;

            var data = MeshLibrary.Get(renderer.MeshId);
            if (data == null)
                continue;

            var mesh = ResolveMesh(renderer.MeshId);
            if (mesh == null)
                continue;

            var world = gameObject.Transform.WorldMatrix;
            if (!frustum.Intersects(data.MeshBounds.Transform(world)))
                continue;

            var color = ReferenceEquals(gameObject, selected)
                ? _highlightColor
                : new Vector4(renderer.Color.X, renderer.Color.Y, renderer.Color.Z, 1f);
            _drawMaterial.Albedo = color;
            _drawMaterial.Texture = ResolveTexture(renderer.TextureId);
            _meshRenderer.Draw(target, mesh, world, viewProj, _drawMaterial);

            LastDrawCalls++;
            if (mesh.Topology == MeshTopology.TriangleList)
                LastTriangles += mesh.IndexCount / 3;
        }
    }

    private static FrameConstants BuildFrameConstants(Scene scene, Vector3 cameraPosition)
    {
        var direction = new Vector3(0.4f, -1f, 0.3f);
        var color = Vector3.One;
        var intensity = 1f;
        var ambient = new Vector3(0.25f, 0.25f, 0.28f);

        foreach (var gameObject in scene.GameObjects)
        {
            var light = gameObject.GetComponent<LightComponent>();
            if (light == null)
                continue;

            var rotation = Quaternion.CreateFromYawPitchRoll(gameObject.Transform.Rotation.Y, gameObject.Transform.Rotation.X, gameObject.Transform.Rotation.Z);
            direction = Vector3.Normalize(Vector3.Transform(new Vector3(0f, -1f, 0f), rotation));
            color = light.Color;
            intensity = light.Intensity;
            break;
        }

        return new FrameConstants
        {
            CameraPosition = new Vector4(cameraPosition, 1f),
            LightDirection = new Vector4(direction, 0f),
            LightColor = new Vector4(color * intensity, 1f),
            AmbientColor = new Vector4(ambient, 1f)
        };
    }

    private IMesh? ResolveMesh(string meshId)
    {
        if (string.IsNullOrEmpty(meshId))
            return null;
        if (_meshCache.TryGetValue(meshId, out var cached))
            return cached;

        var data = MeshLibrary.Get(meshId);
        if (data == null)
            return null;

        var mesh = _meshRenderer.CreateMesh(data);
        _meshCache[meshId] = mesh;
        return mesh;
    }

    private ITexture? ResolveTexture(string textureId)
    {
        if (string.IsNullOrEmpty(textureId))
            return null;
        if (_textureCache.TryGetValue(textureId, out var cached))
            return cached;

        var data = TextureLibrary.Get(textureId);
        if (data == null)
            return null;

        var texture = _meshRenderer.CreateTexture(data);
        _textureCache[textureId] = texture;
        return texture;
    }

    private ICubemap? ResolveSkybox(string skyboxId)
    {
        if (string.IsNullOrEmpty(skyboxId))
            return null;
        if (_skyboxCache.TryGetValue(skyboxId, out var cached))
            return cached;

        var data = SkyboxLibrary.Get(skyboxId);
        if (data == null)
            return null;

        var cubemap = _meshRenderer.CreateCubemap(data);
        _skyboxCache[skyboxId] = cubemap;
        return cubemap;
    }

    public void Dispose()
    {
        foreach (var mesh in _meshCache.Values)
            mesh.Dispose();
        _meshCache.Clear();
        foreach (var texture in _textureCache.Values)
            texture.Dispose();
        _textureCache.Clear();
        foreach (var skybox in _skyboxCache.Values)
            skybox.Dispose();
        _skyboxCache.Clear();
        _gridMesh?.Dispose();
        _meshRenderer.Dispose();
    }
}
