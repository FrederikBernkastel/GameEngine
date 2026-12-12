using System.Numerics;

namespace Engine.Editor;

public class Transform
{
    public Vector3 Position = Vector3.Zero;
    public Vector3 Rotation = Vector3.Zero;
    public Vector3 Scale = Vector3.One;
}

public class GameObject
{
    public string Name { get; set; }
    public Transform Transform { get; set; } = new();

    public GameObject(string name)
    {
        Name = name;
    }
}

public class Scene
{
    public List<GameObject> GameObjects { get; } = new();
    public GameObject? SelectedObject { get; set; }

    public Scene()
    {
        GameObjects.Add(new GameObject("Main Camera"));
        GameObjects.Add(new GameObject("Player"));
        GameObjects.Add(new GameObject("Directional Light"));
        Logger.Info("Scene initialized with default objects.");
    }
}
