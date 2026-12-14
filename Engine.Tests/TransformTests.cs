namespace Engine.Tests;

public class TransformTests
{
    [Fact]
    public void LocalMatrix_TranslationOnly_PlacesPosition()
    {
        var t = new Transform { Position = new Vector3(1, 2, 3) };
        var v = Vector3.Transform(Vector3.Zero, t.LocalMatrix);
        AssertExtensions.Vec3(new Vector3(1, 2, 3), v);
    }

    [Fact]
    public void LocalMatrix_Scale_ScalesPoint()
    {
        var t = new Transform { Scale = new Vector3(2, 3, 4) };
        var v = Vector3.Transform(new Vector3(1, 1, 1), t.LocalMatrix);
        AssertExtensions.Vec3(new Vector3(2, 3, 4), v);
    }

    [Fact]
    public void WorldMatrix_RootEqualsLocal()
    {
        var t = new Transform { Position = new Vector3(5, 0, 0) };
        Assert.Equal(t.LocalMatrix, t.WorldMatrix);
    }

    [Fact]
    public void WorldMatrix_ChildCombinesWithParent()
    {
        var parent = new Transform { Position = new Vector3(10, 0, 0) };
        var child = new Transform { Position = new Vector3(0, 5, 0) };
        child.SetParent(parent);

        var world = Vector3.Transform(Vector3.Zero, child.WorldMatrix);
        AssertExtensions.Vec3(new Vector3(10, 5, 0), world);
    }

    [Fact]
    public void SetParent_UpdatesChildrenList()
    {
        var parent = new Transform();
        var child = new Transform();

        child.SetParent(parent);
        Assert.Contains(child, parent.Children);
        Assert.Same(parent, child.Parent);

        child.SetParent(null);
        Assert.Empty(parent.Children);
        Assert.Null(child.Parent);
    }

    [Fact]
    public void SetParent_Reparent_RemovesFromOldParent()
    {
        var a = new Transform();
        var b = new Transform();
        var child = new Transform();

        child.SetParent(a);
        child.SetParent(b);

        Assert.Empty(a.Children);
        Assert.Contains(child, b.Children);
    }

    [Fact]
    public void SetParent_ToDescendant_IsRejected()
    {
        var root = new Transform();
        var child = new Transform();
        child.SetParent(root);

        root.SetParent(child); // цикл — должен игнорироваться

        Assert.Null(root.Parent);
        Assert.Contains(child, root.Children);
    }

    [Fact]
    public void SetParent_SameParentTwice_IsIdempotent()
    {
        var parent = new Transform();
        var child = new Transform();

        child.SetParent(parent);
        child.SetParent(parent);

        Assert.Single(parent.Children);
    }
}
