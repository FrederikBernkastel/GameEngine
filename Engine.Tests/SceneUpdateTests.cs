namespace Engine.Tests;

public class SceneUpdateTests
{
    [Fact]
    public void Update_SpinComponent_RotatesObject()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();
        var go = scene.CreateGameObject("Spinner");
        var spin = go.AddComponent<SpinComponent>();
        spin.AngularVelocity = new Vector3(0f, 2f, 0f);

        scene.Update(0.5f);

        Assert.Equal(1f, go.Transform.Rotation.Y, 4);
    }

    [Fact]
    public void Update_SkipsInactiveObjectAndDisabledComponent()
    {
        var scene = new Scene();
        scene.GameObjects.Clear();

        var inactive = scene.CreateGameObject("Inactive");
        inactive.Active = false;
        inactive.AddComponent<SpinComponent>();

        var disabled = scene.CreateGameObject("Disabled");
        disabled.AddComponent<SpinComponent>().Enabled = false;

        scene.Update(1f);

        Assert.Equal(Vector3.Zero, inactive.Transform.Rotation);
        Assert.Equal(Vector3.Zero, disabled.Transform.Rotation);
    }
}
