namespace Engine.SceneGraph;

/// <summary>
/// Модель сцены: набор объектов и быстрый доступ к активной камере.
/// Выбор объекта для редактора хранится отдельно (UI-состояние), а не здесь.
/// </summary>
public class Scene
{
    public List<GameObject> GameObjects { get; } = new();

    public Scene()
    {
        var camera = new GameObject("Main Camera");
        camera.Transform.Position = new Vector3(0f, 3f, -8f);
        camera.AddComponent<CameraComponent>().IsMain = true;

        var light = new GameObject("Directional Light");
        light.Transform.Rotation = new Vector3(-0.7f, 0.6f, 0f);
        light.AddComponent<LightComponent>();

        var ground = new GameObject("Ground");
        ground.Transform.Position = new Vector3(0f, -1.5f, 0f);
        ground.AddComponent<MeshRendererComponent>().MeshId = "plane";

        var cube = new GameObject("Cube");
        cube.AddComponent<MeshRendererComponent>().MeshId = "cube";

        var sphere = new GameObject("Sphere");
        sphere.Transform.Position = new Vector3(2.5f, 0f, 0f);
        sphere.AddComponent<MeshRendererComponent>().MeshId = "sphere";

        GameObjects.Add(camera);
        GameObjects.Add(light);
        GameObjects.Add(ground);
        GameObjects.Add(cube);
        GameObjects.Add(sphere);
    }

    /// <summary>Первая камера, помеченная как основная, иначе — любая камера сцены.</summary>
    public CameraComponent? ActiveCamera
    {
        get
        {
            var cameras = GameObjects.SelectMany(g => g.Components).OfType<CameraComponent>();
            foreach (var camera in cameras)
                if (camera.IsMain) return camera;
            return cameras.FirstOrDefault();
        }
    }

    /// <summary>Обновляет все активные объекты и включённые компоненты (режим Play).</summary>
    public void Update(float deltaTime)
    {
        foreach (var gameObject in GameObjects)
        {
            if (!gameObject.Active)
                continue;

            foreach (var component in gameObject.Components)
            {
                if (component.Enabled)
                    component.Update(deltaTime);
            }
        }
    }

    public GameObject CreateGameObject(string name, GameObject? parent = null)
    {
        var gameObject = new GameObject(name);
        if (parent != null)
            gameObject.Transform.SetParent(parent.Transform);

        GameObjects.Add(gameObject);
        return gameObject;
    }

    public bool RemoveGameObject(GameObject gameObject) => GameObjects.Remove(gameObject);

    /// <summary>Удаляет объект вместе со всеми потомками.</summary>
    public bool Destroy(GameObject gameObject)
    {
        if (!GameObjects.Contains(gameObject))
            return false;

        gameObject.Transform.SetParent(null);
        DestroyRecursive(gameObject);
        return true;
    }

    private void DestroyRecursive(GameObject gameObject)
    {
        foreach (var child in gameObject.Children.ToList())
            DestroyRecursive(child);

        GameObjects.Remove(gameObject);
    }
}
