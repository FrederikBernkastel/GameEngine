namespace Engine.Tests;

public class SceneRendererTests
{
    private static Scene SceneWith(params (string Name, string MeshId)[] objects)
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        foreach (var (name, meshId) in objects)
            scene.CreateGameObject(name).AddComponent<MeshRendererComponent>().MeshId = meshId;
        return scene;
    }

    private static void Render(SceneRenderer sr, Scene scene, GameObject? selected = null)
        => sr.Render(null!, scene, Matrix4x4.Identity, Matrix4x4.Identity, Vector3.Zero, selected, drawGrid: false, wireframe: false);

    [Fact]
    public void Render_DrawsOnlyMeshRendererObjects()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        scene.CreateGameObject("WithMesh").AddComponent<MeshRendererComponent>().MeshId = "cube";
        scene.CreateGameObject("NoMesh");

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Single(renderer.Draws);
    }

    [Fact]
    public void Render_SkipsInvisible()
    {
        var scene = SceneWith(("Cube", "cube"));
        scene.GameObjects[0].GetComponent<MeshRendererComponent>()!.Visible = false;

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Empty(renderer.Draws);
    }

    [Fact]
    public void Render_SkipsInactiveObject()
    {
        var scene = SceneWith(("Cube", "cube"));
        scene.GameObjects[0].Active = false;

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Empty(renderer.Draws);
    }

    [Fact]
    public void Render_UnknownMeshId_IsSkipped()
    {
        var scene = SceneWith(("X", "nope"));

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Empty(renderer.Draws);
        Assert.Equal(0, renderer.CreateMeshCalls);
    }

    [Fact]
    public void Render_CachesMeshesByMeshId()
    {
        var scene = SceneWith(("A", "cube"), ("B", "cube"), ("C", "sphere"));

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Equal(3, renderer.Draws.Count);
        Assert.Equal(2, renderer.CreateMeshCalls); // cube (общий) + sphere
    }

    [Fact]
    public void Render_SelectedObject_UsesHighlightMaterial()
    {
        var scene = SceneWith(("A", "cube"), ("B", "cube"));

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene, scene.GameObjects[1]);

        Assert.NotEqual(renderer.Draws[0].Albedo, renderer.Draws[1].Albedo);
    }

    [Fact]
    public void Render_BuildsFrameConstantsFromLight()
    {
        var scene = SceneWith(("A", "cube"));
        var light = scene.CreateGameObject("Light");
        var lightComponent = light.AddComponent<LightComponent>();
        lightComponent.Color = new Vector3(1f, 0f, 0f);
        lightComponent.Intensity = 2f;
        light.Transform.Rotation = Vector3.Zero; // forward == (0,-1,0)

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        sr.Render(null!, scene, Matrix4x4.Identity, Matrix4x4.Identity, new Vector3(7, 8, 9), null, drawGrid: false, wireframe: false);

        var frame = renderer.LastFrame!.Value;
        AssertExtensions.Vec3(new Vector3(7, 8, 9), new Vector3(frame.CameraPosition.X, frame.CameraPosition.Y, frame.CameraPosition.Z));
        AssertExtensions.Vec3(new Vector3(0, -1, 0), new Vector3(frame.LightDirection.X, frame.LightDirection.Y, frame.LightDirection.Z));
        AssertExtensions.Vec3(new Vector3(2, 0, 0), new Vector3(frame.LightColor.X, frame.LightColor.Y, frame.LightColor.Z));
    }

    [Fact]
    public void Render_DrawGrid_DrawsLineGridFirst()
    {
        var scene = SceneWith(("A", "cube"));
        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        sr.Render(null!, scene, Matrix4x4.Identity, Matrix4x4.Identity, Vector3.Zero, null, drawGrid: true, wireframe: false);

        Assert.Equal(2, renderer.Draws.Count); // сетка + куб
        Assert.Equal(MeshTopology.LineList, ((RecordingMeshRenderer.FakeMesh)renderer.Draws[0].Mesh).Topology);
    }

    [Fact]
    public void Render_SetsWireframeFlag()
    {
        var scene = SceneWith(("A", "cube"));
        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        sr.Render(null!, scene, Matrix4x4.Identity, Matrix4x4.Identity, Vector3.Zero, null, drawGrid: false, wireframe: true);

        Assert.True(renderer.Wireframe);
    }

    [Fact]
    public void Render_ObjectWithTexture_ResolvesAndBindsTexture()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        var go = scene.CreateGameObject("Tex");
        var mr = go.AddComponent<MeshRendererComponent>();
        mr.MeshId = "cube";
        mr.TextureId = "checker";

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Single(renderer.Draws);
        Assert.NotNull(renderer.Draws[0].Texture);
        Assert.Single(renderer.CreatedTextures);
    }

    [Fact]
    public void Render_ObjectWithoutTexture_BindsNoTexture()
    {
        var scene = SceneWith(("A", "cube"));

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Null(renderer.Draws[0].Texture);
    }

    [Fact]
    public void Render_CountsDrawCallsAndTriangles()
    {
        var scene = SceneWith(("A", "cube"), ("B", "cube"));
        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        Render(sr, scene);

        Assert.Equal(2, sr.LastDrawCalls);
        Assert.Equal(24, sr.LastTriangles); // 2 куба * 12 треугольников
    }

    [Fact]
    public void Render_CullsObjectsOutsideFrustum()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();

        var visible = scene.CreateGameObject("Visible"); // в начале координат
        visible.AddComponent<MeshRendererComponent>().MeshId = "cube";

        var behind = scene.CreateGameObject("Behind");
        behind.Transform.Position = new Vector3(0, 0, -50); // за камерой
        behind.AddComponent<MeshRendererComponent>().MeshId = "cube";

        var view = CameraMatrices.GetView(new Vector3(0, 0, -10), Vector3.Zero, Vector3.UnitY);
        var proj = CameraMatrices.GetProjection(MathF.PI / 4f, 1f, 0.1f, 100f);

        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        sr.Render(null!, scene, view, proj, new Vector3(0, 0, -10), null, drawGrid: false, wireframe: false);

        Assert.Single(renderer.Draws);
    }

    [Fact]
    public void Render_DrawsSky_WhenEnabled()
    {
        var scene = SceneWith(("A", "cube"));
        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer) { SkyEnabled = true };

        Render(sr, scene);

        Assert.Equal(1, renderer.SkyDraws);
    }

    [Fact]
    public void RenderShadowMap_DrawsShadowForVisibleMeshes()
    {
        var scene = SceneWith(("A", "cube"), ("B", "sphere"));
        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer);

        sr.RenderShadowMap(scene);

        Assert.Equal(2, renderer.ShadowDraws);
    }

    [Fact]
    public void Render_DrawsSkybox_WhenEnabled()
    {
        var scene = SceneWith(("A", "cube"));
        var renderer = new RecordingMeshRenderer();
        using var sr = new SceneRenderer(renderer) { SkyEnabled = true, SkyboxEnabled = true };

        Render(sr, scene);

        Assert.Equal(1, renderer.SkyboxDraws);
        Assert.Empty(renderer.CreatedTextures);
    }

    [Fact]
    public void Dispose_DisposesMeshesAndRenderer()
    {
        var scene = SceneWith(("A", "cube"));

        var renderer = new RecordingMeshRenderer();
        var sr = new SceneRenderer(renderer);
        Render(sr, scene);
        sr.Dispose();

        Assert.True(renderer.Disposed);
        Assert.All(renderer.CreatedMeshes, m => Assert.True(((RecordingMeshRenderer.FakeMesh)m).Disposed));
    }
}
