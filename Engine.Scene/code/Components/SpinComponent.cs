namespace Engine.SceneGraph;

/// <summary>Демо-компонент: вращает объект с заданной угловой скоростью (рад/с по осям).</summary>
public class SpinComponent : Component
{
    public Vector3 AngularVelocity { get; set; } = new Vector3(0f, 1f, 0f);

    public override void Update(float deltaTime)
        => Owner.Transform.Rotation += AngularVelocity * deltaTime;
}
