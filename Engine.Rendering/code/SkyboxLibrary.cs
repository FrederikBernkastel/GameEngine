namespace Engine.Rendering;

/// <summary>Реестр кубических карт (встроенная процедурная + импортированные).</summary>
public static class SkyboxLibrary
{
    private static readonly Dictionary<string, SkyboxData> Skyboxes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gradient"] = SkyboxFactory.CreateGradient(64, new Vector3(0.10f, 0.15f, 0.25f), new Vector3(0.40f, 0.45f, 0.55f))
    };

    public static SkyboxData? Get(string skyboxId)
        => !string.IsNullOrEmpty(skyboxId) && Skyboxes.TryGetValue(skyboxId, out var data) ? data : null;

    public static bool Contains(string skyboxId)
        => !string.IsNullOrEmpty(skyboxId) && Skyboxes.ContainsKey(skyboxId);

    public static void Register(string skyboxId, SkyboxData data)
    {
        if (string.IsNullOrEmpty(skyboxId))
            throw new ArgumentException("skyboxId не может быть пустым.", nameof(skyboxId));
        Skyboxes[skyboxId] = data;
    }

    public static IEnumerable<string> Names => Skyboxes.Keys;
}
