using System.Text.Json;

namespace Engine.Editor;

/// <summary>
/// Сериализация сцены в JSON и восстановление. Иерархия хранится индексами объектов.
/// </summary>
public static class SceneSerializer
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Save(Scene scene)
    {
        var dto = new SceneDto();
        var index = new Dictionary<GameObject, int>();
        for (int i = 0; i < scene.GameObjects.Count; i++)
            index[scene.GameObjects[i]] = i;

        foreach (var gameObject in scene.GameObjects)
        {
            var objectDto = new GameObjectDto
            {
                Name = gameObject.Name,
                Active = gameObject.Active,
                Parent = gameObject.Parent != null && index.TryGetValue(gameObject.Parent, out int parentIndex) ? parentIndex : -1,
                Position = ToArray(gameObject.Transform.Position),
                Rotation = ToArray(gameObject.Transform.Rotation),
                Scale = ToArray(gameObject.Transform.Scale)
            };

            var meshRenderer = gameObject.GetComponent<MeshRendererComponent>();
            if (meshRenderer != null)
                objectDto.MeshRenderer = new MeshRendererDto
                {
                    MeshId = meshRenderer.MeshId,
                    MaterialId = meshRenderer.MaterialId,
                    TextureId = meshRenderer.TextureId,
                    Visible = meshRenderer.Visible,
                    Color = ToArray(meshRenderer.Color)
                };

            var camera = gameObject.GetComponent<CameraComponent>();
            if (camera != null)
                objectDto.Camera = new CameraDto { Fov = camera.Fov, Near = camera.Near, Far = camera.Far, IsMain = camera.IsMain };

            var light = gameObject.GetComponent<LightComponent>();
            if (light != null)
                objectDto.Light = new LightDto { Type = (int)light.Type, Color = ToArray(light.Color), Intensity = light.Intensity };

            var spin = gameObject.GetComponent<SpinComponent>();
            if (spin != null)
                objectDto.Spin = ToArray(spin.AngularVelocity);

            dto.Objects.Add(objectDto);
        }

        return JsonSerializer.Serialize(dto, Options);
    }

    public static void Apply(Scene scene, string json)
    {
        SceneDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<SceneDto>(json);
        }
        catch (Exception ex)
        {
            Logger.Error($"Scene deserialize failed: {ex.Message}");
            return;
        }

        if (dto == null)
            return;

        scene.GameObjects.Clear();
        var created = new List<GameObject>(dto.Objects.Count);

        foreach (var objectDto in dto.Objects)
        {
            var gameObject = new GameObject(string.IsNullOrEmpty(objectDto.Name) ? "Object" : objectDto.Name)
            {
                Active = objectDto.Active
            };
            gameObject.Transform.Position = ToVector(objectDto.Position);
            gameObject.Transform.Rotation = ToVector(objectDto.Rotation);
            gameObject.Transform.Scale = ToVector(objectDto.Scale, Vector3.One);

            if (objectDto.MeshRenderer is { } meshRenderer)
            {
                var component = gameObject.AddComponent<MeshRendererComponent>();
                component.MeshId = meshRenderer.MeshId;
                component.MaterialId = meshRenderer.MaterialId;
                component.TextureId = meshRenderer.TextureId;
                component.Visible = meshRenderer.Visible;
                component.Color = meshRenderer.Color is { Length: 4 }
                    ? new Vector4(meshRenderer.Color[0], meshRenderer.Color[1], meshRenderer.Color[2], meshRenderer.Color[3])
                    : Vector4.One;
            }

            if (objectDto.Camera is { } camera)
            {
                var component = gameObject.AddComponent<CameraComponent>();
                component.Fov = camera.Fov;
                component.Near = camera.Near;
                component.Far = camera.Far;
                component.IsMain = camera.IsMain;
            }

            if (objectDto.Light is { } light)
            {
                var component = gameObject.AddComponent<LightComponent>();
                component.Type = (LightType)light.Type;
                component.Color = ToVector(light.Color, Vector3.One);
                component.Intensity = light.Intensity;
            }

            if (objectDto.Spin is { Length: 3 } spin)
                gameObject.AddComponent<SpinComponent>().AngularVelocity = new Vector3(spin[0], spin[1], spin[2]);

            scene.GameObjects.Add(gameObject);
            created.Add(gameObject);
        }

        for (int i = 0; i < dto.Objects.Count; i++)
        {
            int parentIndex = dto.Objects[i].Parent;
            if (parentIndex >= 0 && parentIndex < created.Count && parentIndex != i)
                created[i].Transform.SetParent(created[parentIndex].Transform);
        }
    }

    public static Scene Load(string json)
    {
        var scene = new Scene();
        Apply(scene, json);
        return scene;
    }

    private static float[] ToArray(Vector3 value) => new[] { value.X, value.Y, value.Z };

    private static float[] ToArray(Vector4 value) => new[] { value.X, value.Y, value.Z, value.W };

    private static Vector3 ToVector(float[] values, Vector3 fallback = default)
        => values.Length == 3 ? new Vector3(values[0], values[1], values[2]) : fallback;
}
