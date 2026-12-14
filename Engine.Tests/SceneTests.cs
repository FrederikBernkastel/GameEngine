namespace Engine.Tests;

public class SceneTests
{
    [Fact]
    public void DefaultScene_HasFiveObjects()
    {
        var scene = new Scene();
        Assert.Equal(5, scene.GameObjects.Count);
    }

    [Fact]
    public void ActiveCamera_IsMainCamera()
    {
        var scene = new Scene();
        var cam = scene.ActiveCamera;

        Assert.NotNull(cam);
        Assert.True(cam!.IsMain);
        Assert.Equal("Main Camera", cam.Owner.Name);
    }

    [Fact]
    public void CreateGameObject_AddsAndParents()
    {
        var scene = new Scene();
        var parent = scene.GameObjects[0];

        var go = scene.CreateGameObject("Child", parent);

        Assert.Contains(go, scene.GameObjects);
        Assert.Same(parent, go.Parent);
    }

    [Fact]
    public void Destroy_RemovesSubtree()
    {
        var scene = new Scene();
        var root = scene.CreateGameObject("Root");
        var child = scene.CreateGameObject("Child", root);
        var grand = scene.CreateGameObject("Grand", child);

        bool result = scene.Destroy(root);

        Assert.True(result);
        Assert.DoesNotContain(root, scene.GameObjects);
        Assert.DoesNotContain(child, scene.GameObjects);
        Assert.DoesNotContain(grand, scene.GameObjects);
    }

    [Fact]
    public void Destroy_UnknownObject_ReturnsFalse()
    {
        var scene = new Scene();
        var orphan = new GameObject("Orphan");

        Assert.False(scene.Destroy(orphan));
    }
}
