namespace Engine.SceneGraph;

/// <summary>
/// Узел сцены: имя, трансформ и набор компонентов.
/// </summary>
public class GameObject
{
    private readonly List<Component> _components = new();

    public string Name { get; set; }
    public Transform Transform { get; }
    public bool Active { get; set; } = true;

    public IReadOnlyList<Component> Components => _components;

    public GameObject? Parent => Transform.Parent?.Owner;
    public IEnumerable<GameObject> Children => Transform.Children.Select(t => t.Owner);

    public GameObject(string name)
    {
        Name = name;
        Transform = new Transform { Owner = this };
    }

    public T AddComponent<T>() where T : Component, new()
    {
        var component = new T { Owner = this };
        _components.Add(component);
        return component;
    }

    public T? GetComponent<T>() where T : Component
        => _components.OfType<T>().FirstOrDefault();

    public bool RemoveComponent(Component component) => _components.Remove(component);
}
