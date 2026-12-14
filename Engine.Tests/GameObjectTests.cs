namespace Engine.Tests;

public class GameObjectTests
{
    [Fact]
    public void AddComponent_SetsOwner_AndStores()
    {
        var go = new GameObject("X");
        var mr = go.AddComponent<MeshRendererComponent>();

        Assert.Same(go, mr.Owner);
        Assert.Contains(mr, go.Components);
    }

    [Fact]
    public void GetComponent_ReturnsAddedOrNull()
    {
        var go = new GameObject("X");
        Assert.Null(go.GetComponent<MeshRendererComponent>());

        var mr = go.AddComponent<MeshRendererComponent>();
        Assert.Same(mr, go.GetComponent<MeshRendererComponent>());
    }

    [Fact]
    public void RemoveComponent_Works()
    {
        var go = new GameObject("X");
        var mr = go.AddComponent<MeshRendererComponent>();

        Assert.True(go.RemoveComponent(mr));
        Assert.Empty(go.Components);
    }

    [Fact]
    public void Transform_OwnerIsSet()
    {
        var go = new GameObject("X");
        Assert.Same(go, go.Transform.Owner);
    }

    [Fact]
    public void ParentChildren_ReflectTransformHierarchy()
    {
        var parent = new GameObject("P");
        var child = new GameObject("C");

        child.Transform.SetParent(parent.Transform);

        Assert.Same(parent, child.Parent);
        Assert.Contains(child, parent.Children);
    }
}
