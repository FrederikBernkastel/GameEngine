namespace Engine.Tests;

public class EditorContextTests
{
    [Fact]
    public void CreateObject_AddsAndSelects_UndoRemoves_RedoRestores()
    {
        var ctx = new EditorContext();
        int before = ctx.Scene.GameObjects.Count;

        var go = ctx.CreateObject("New", "cube");

        Assert.Equal(before + 1, ctx.Scene.GameObjects.Count);
        Assert.Same(go, ctx.Selected);

        ctx.Undo.Undo();
        Assert.Equal(before, ctx.Scene.GameObjects.Count);

        ctx.Undo.Redo();
        Assert.Equal(before + 1, ctx.Scene.GameObjects.Count);
    }

    [Fact]
    public void DeleteSelected_UndoRestores()
    {
        var ctx = new EditorContext();
        ctx.Selected = ctx.Scene.GameObjects.First(g => g.Name == "Cube");
        int before = ctx.Scene.GameObjects.Count;

        ctx.DeleteSelected();

        Assert.Equal(before - 1, ctx.Scene.GameObjects.Count);
        Assert.Null(ctx.Selected);

        ctx.Undo.Undo();
        Assert.Equal(before, ctx.Scene.GameObjects.Count);
    }

    [Fact]
    public void BeginEdit_IsIdempotent_EndEditPushesSingleCommand()
    {
        var ctx = new EditorContext();
        var mainCamera = ctx.Scene.GameObjects[0];

        ctx.BeginEdit();
        mainCamera.Transform.Position = new Vector3(9, 9, 9);
        ctx.BeginEdit(); // повторный вызов не должен перезаписывать снимок
        ctx.EndEdit();

        Assert.True(ctx.Undo.CanUndo);

        ctx.Undo.Undo();
        Assert.NotEqual(new Vector3(9, 9, 9), ctx.Scene.GameObjects[0].Transform.Position);
    }

    [Fact]
    public void EndEdit_WhenNothingChanged_DoesNotPush()
    {
        var ctx = new EditorContext();

        ctx.BeginEdit();
        ctx.EndEdit();

        Assert.False(ctx.Undo.CanUndo);
    }

    [Fact]
    public void NewScene_ResetsToDefaults_AndClearsUndoAndSelection()
    {
        var ctx = new EditorContext();
        ctx.CreateObject("X");
        Assert.True(ctx.Undo.CanUndo);

        ctx.NewScene();

        Assert.Equal(5, ctx.Scene.GameObjects.Count);
        Assert.False(ctx.Undo.CanUndo);
        Assert.Null(ctx.Selected);
    }

    [Fact]
    public void ReplaceScene_SwapsSceneInstance()
    {
        var ctx = new EditorContext();
        var original = ctx.Scene;

        ctx.ReplaceScene(SceneSerializer.Save(new Scene()));

        Assert.NotSame(original, ctx.Scene);
        Assert.Null(ctx.Selected);
    }

    [Fact]
    public void GetCameraMatrices_SceneMode_UsesEditorCamera()
    {
        var ctx = new EditorContext();
        var (view, proj, _) = ctx.GetCameraMatrices(1.5f);

        Assert.Equal(ctx.Camera.GetView(), view);
        Assert.Equal(ctx.Camera.GetProjection(1.5f), proj);
    }

    [Fact]
    public void GetCameraMatrices_GameMode_UsesActiveSceneCamera()
    {
        var ctx = new EditorContext { ViewMode = ViewMode.Game };
        var (view, _, _) = ctx.GetCameraMatrices(1f);

        Assert.Equal(ctx.Scene.ActiveCamera!.GetView(), view);
    }

    [Fact]
    public void Undo_RebuildsSceneInstance()
    {
        var ctx = new EditorContext();
        var sceneRef = ctx.Scene;

        ctx.CreateObject("X");
        ctx.Undo.Undo();

        Assert.NotSame(sceneRef, ctx.Scene); // сцена пересоздаётся из снапшота
    }

    [Fact]
    public void Undo_PreservesSelectionByName()
    {
        var ctx = new EditorContext();
        var cube = ctx.Scene.GameObjects.First(g => g.Name == "Cube");
        ctx.Selected = cube;

        ctx.BeginEdit();
        cube.Transform.Position = new Vector3(5, 5, 5);
        ctx.EndEdit();

        ctx.Undo.Undo();

        Assert.NotNull(ctx.Selected);
        Assert.Equal("Cube", ctx.Selected!.Name);
    }

    [Fact]
    public void DuplicateSelected_ClonesObjectWithComponents_AndUndoReverts()
    {
        var ctx = new EditorContext();
        ctx.Selected = ctx.Scene.GameObjects.First(g => g.Name == "Cube");

        var clone = ctx.DuplicateSelected();

        Assert.NotNull(clone);
        Assert.Equal("Cube (Copy)", clone!.Name);
        Assert.NotNull(clone.GetComponent<MeshRendererComponent>());
        Assert.Equal(6, ctx.Scene.GameObjects.Count);

        ctx.Undo.Undo();
        Assert.Equal(5, ctx.Scene.GameObjects.Count);
    }

    [Fact]
    public void DuplicateSelected_ClonesHierarchy()
    {
        var ctx = new EditorContext();
        var root = ctx.Scene.CreateGameObject("Root");
        ctx.Scene.CreateGameObject("Child", root);
        ctx.Selected = root;

        var clone = ctx.DuplicateSelected();

        Assert.NotNull(clone);
        Assert.Single(clone!.Children);
        Assert.Equal("Child (Copy)", clone.Children.First().Name);
    }

    [Fact]
    public void FrameAll_SetsReasonableCameraDistance()
    {
        var ctx = new EditorContext();
        ctx.Camera.Distance = 1f;

        ctx.FrameAll();

        Assert.True(ctx.Camera.Distance >= 2f);
    }

    [Fact]
    public void ImportMesh_CreatesObjectWithRenderer_AndUndoReverts()
    {
        var ctx = new EditorContext();
        int before = ctx.Scene.GameObjects.Count;

        var go = ctx.ImportMesh("Imported", "cube");

        Assert.Equal(before + 1, ctx.Scene.GameObjects.Count);
        Assert.Equal("cube", go.GetComponent<MeshRendererComponent>()!.MeshId);

        ctx.Undo.Undo();
        Assert.Equal(before, ctx.Scene.GameObjects.Count);
    }

    [Fact]
    public void Play_UpdatesScene_StopRestoresSnapshot()
    {
        var ctx = new EditorContext();
        var cube = ctx.Scene.GameObjects.First(g => g.Name == "Cube");
        cube.AddComponent<SpinComponent>().AngularVelocity = new Vector3(0f, 1f, 0f);

        ctx.Play();
        Assert.Equal(PlayState.Playing, ctx.PlayState);
        Assert.Equal(ViewMode.Game, ctx.ViewMode);

        ctx.Update(1f);
        Assert.NotEqual(0f, ctx.Scene.GameObjects.First(g => g.Name == "Cube").Transform.Rotation.Y);

        ctx.Stop();
        Assert.Equal(PlayState.Stopped, ctx.PlayState);
        Assert.Equal(0f, ctx.Scene.GameObjects.First(g => g.Name == "Cube").Transform.Rotation.Y, 4);
    }

    [Fact]
    public void Pause_FreezesUpdates()
    {
        var ctx = new EditorContext();
        ctx.Scene.GameObjects.First(g => g.Name == "Cube").AddComponent<SpinComponent>();

        ctx.Play();
        ctx.Update(1f);
        float afterPlaying = ctx.Scene.GameObjects.First(g => g.Name == "Cube").Transform.Rotation.Y;

        ctx.Pause();
        ctx.Update(1f);

        Assert.Equal(afterPlaying, ctx.Scene.GameObjects.First(g => g.Name == "Cube").Transform.Rotation.Y, 4);
    }

    [Fact]
    public void CopyPaste_ClonesCopiedObject()
    {
        var ctx = new EditorContext();
        ctx.Selected = ctx.Scene.GameObjects.First(g => g.Name == "Cube");

        ctx.CopySelected();
        var pasted = ctx.Paste();

        Assert.NotNull(pasted);
        Assert.Equal("Cube (Copy)", pasted!.Name);
        Assert.Equal(6, ctx.Scene.GameObjects.Count);
    }

    [Fact]
    public void Paste_WithoutCopy_ReturnsNull()
        => Assert.Null(new EditorContext().Paste());

    [Fact]
    public void Reparent_SetsParent_AndUndoRestores()
    {
        var ctx = new EditorContext();
        var cube = ctx.Scene.GameObjects.First(g => g.Name == "Cube");
        var sphere = ctx.Scene.GameObjects.First(g => g.Name == "Sphere");

        Assert.True(ctx.Reparent(cube, sphere));
        Assert.Same(sphere, ctx.Scene.GameObjects.First(g => g.Name == "Cube").Parent);

        ctx.Undo.Undo();
        Assert.Null(ctx.Scene.GameObjects.First(g => g.Name == "Cube").Parent);
    }

    [Fact]
    public void Reparent_ToDescendant_IsRejected()
    {
        var ctx = new EditorContext();
        var root = ctx.Scene.CreateGameObject("Root");
        var child = ctx.Scene.CreateGameObject("Child", root);

        Assert.False(ctx.Reparent(root, child)); // child — потомок root
    }

    [Fact]
    public void MultiSelect_DeleteRemovesAllSelected()
    {
        var ctx = new EditorContext();
        ctx.Selected = ctx.Scene.GameObjects.First(g => g.Name == "Cube");
        ctx.SelectAdditive(ctx.Scene.GameObjects.First(g => g.Name == "Sphere"));

        Assert.Equal(2, ctx.Selection.Count);

        ctx.DeleteSelected();
        Assert.Equal(3, ctx.Scene.GameObjects.Count);
    }

    [Fact]
    public void MultiSelect_DuplicateClonesAllSelected()
    {
        var ctx = new EditorContext();
        ctx.Selected = ctx.Scene.GameObjects.First(g => g.Name == "Cube");
        ctx.SelectAdditive(ctx.Scene.GameObjects.First(g => g.Name == "Sphere"));

        ctx.DuplicateSelected();

        Assert.Equal(7, ctx.Scene.GameObjects.Count);
        Assert.Equal(2, ctx.Selection.Count);
    }
}
