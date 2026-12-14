namespace Engine.Tests;

public class SceneSerializerTests
{
    [Fact]
    public void RoundTrip_PreservesObjectCount_AndActiveCamera()
    {
        var scene = new Scene();

        var loaded = SceneSerializer.Load(SceneSerializer.Save(scene));

        Assert.Equal(scene.GameObjects.Count, loaded.GameObjects.Count);
        Assert.NotNull(loaded.ActiveCamera);
    }

    [Fact]
    public void RoundTrip_PreservesTransformsAndHierarchy()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        var parent = scene.CreateGameObject("Parent");
        parent.Transform.Position = new Vector3(1, 2, 3);
        var child = scene.CreateGameObject("Child", parent);
        child.Transform.Position = new Vector3(0, 5, 0);

        var loaded = SceneSerializer.Load(SceneSerializer.Save(scene));

        var loadedParent = loaded.GameObjects.Single(g => g.Name == "Parent");
        var loadedChild = loaded.GameObjects.Single(g => g.Name == "Child");
        AssertExtensions.Vec3(new Vector3(1, 2, 3), loadedParent.Transform.Position);
        Assert.Same(loadedParent, loadedChild.Parent);
    }

    [Fact]
    public void RoundTrip_PreservesAllComponentTypes()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        var go = scene.CreateGameObject("Obj");
        go.AddComponent<MeshRendererComponent>().MeshId = "sphere";
        var cam = go.AddComponent<CameraComponent>();
        cam.Fov = 1.2f;
        cam.Near = 0.3f;
        cam.Far = 250f;
        cam.IsMain = true;
        var light = go.AddComponent<LightComponent>();
        light.Intensity = 2.5f;
        light.Color = new Vector3(0.1f, 0.2f, 0.3f);

        var loaded = SceneSerializer.Load(SceneSerializer.Save(scene));
        var loadedGo = loaded.GameObjects.Single();

        Assert.Equal("sphere", loadedGo.GetComponent<MeshRendererComponent>()!.MeshId);

        var loadedCam = loadedGo.GetComponent<CameraComponent>()!;
        Assert.Equal(1.2f, loadedCam.Fov, 5);
        Assert.Equal(0.3f, loadedCam.Near, 5);
        Assert.Equal(250f, loadedCam.Far, 5);
        Assert.True(loadedCam.IsMain);

        var loadedLight = loadedGo.GetComponent<LightComponent>()!;
        Assert.Equal(2.5f, loadedLight.Intensity, 5);
        AssertExtensions.Vec3(new Vector3(0.1f, 0.2f, 0.3f), loadedLight.Color);
    }

    [Fact]
    public void Save_ProducesParseableJson()
    {
        var scene = new Scene();
        string json = SceneSerializer.Save(scene);
        Assert.False(string.IsNullOrWhiteSpace(json));
        Assert.Contains("\"Objects\"", json);
    }

    [Fact]
    public void Apply_ReplacesExistingContents()
    {
        var source = new Scene();          // 5 объектов
        var target = new Scene();          // 5 объектов

        SceneSerializer.Apply(target, SceneSerializer.Save(source));

        Assert.Equal(source.GameObjects.Count, target.GameObjects.Count);
    }

    [Fact]
    public void Apply_InvalidJson_LeavesSceneUnchanged()
    {
        var scene = new Scene();
        int before = scene.GameObjects.Count;

        SceneSerializer.Apply(scene, "{ это не json ");

        Assert.Equal(before, scene.GameObjects.Count);
    }

    [Fact]
    public void Apply_SelfParentIndex_IsIgnored()
    {
        const string json = "{\"Objects\":[{\"Name\":\"A\",\"Parent\":0}]}";
        var scene = new Scene();

        SceneSerializer.Apply(scene, json);

        Assert.Single(scene.GameObjects);
        Assert.Null(scene.GameObjects[0].Parent);
    }

    [Fact]
    public void Apply_EmptyScene_ResultsInNoObjects()
    {
        var scene = new Scene();
        SceneSerializer.Apply(scene, "{\"Objects\":[]}");
        Assert.Empty(scene.GameObjects);
    }

    [Fact]
    public void RoundTrip_PreservesTextureId()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        var go = scene.CreateGameObject("Tex");
        go.AddComponent<MeshRendererComponent>().TextureId = "checker";

        var loaded = SceneSerializer.Load(SceneSerializer.Save(scene));

        Assert.Equal("checker", loaded.GameObjects.Single().GetComponent<MeshRendererComponent>()!.TextureId);
    }

    [Fact]
    public void RoundTrip_PreservesSpinComponent()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        var go = scene.CreateGameObject("Spinner");
        go.AddComponent<SpinComponent>().AngularVelocity = new Vector3(1f, 2f, 3f);

        var loaded = SceneSerializer.Load(SceneSerializer.Save(scene));

        var spin = loaded.GameObjects.Single().GetComponent<SpinComponent>();
        Assert.NotNull(spin);
        AssertExtensions.Vec3(new Vector3(1, 2, 3), spin!.AngularVelocity);
    }
}
