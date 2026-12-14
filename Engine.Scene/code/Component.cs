namespace Engine.SceneGraph;

/// <summary>
/// Базовый компонент. Привязывается к владельцу при добавлении через <see cref="GameObject.AddComponent{T}"/>.
/// </summary>
public abstract class Component
{
    public GameObject Owner { get; internal set; } = null!;
    public bool Enabled { get; set; } = true;

    /// <summary>Вызывается каждый кадр в режиме Play. По умолчанию — ничего.</summary>
    public virtual void Update(float deltaTime) { }
}
