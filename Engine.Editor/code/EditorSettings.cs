using System.Numerics;

namespace Engine.Editor;

public class EditorSettings
{
    public bool IsDarkTheme { get; set; } = true;
    public float WindowRounding { get; set; } = 4.0f;
    public float FrameRounding { get; set; } = 2.0f;

    public bool ShowConsoleTimestamps { get; set; } = true;
    public bool AutoScrollConsole { get; set; } = true;
    public bool SaveLayoutOnExit { get; set; } = false;

    public bool UseCustomColors { get; set; } = false;
    public Dictionary<string, Vector4> CustomColors { get; set; } = new();

    public string IconFontPath { get; set; } = "fa-solid-900.ttf";

    // Новое свойство: Имя проекта
    public string ProjectName { get; set; } = "MyGame";

    // Состояние редакторской камеры (сохраняется между запусками)
    public float[] EditorCameraPosition { get; set; } = new float[] { 0f, 5f, -10f };
    public float EditorCameraYaw { get; set; } = 0f;
    public float EditorCameraPitch { get; set; } = -0.35f;
    public float EditorCameraDistance { get; set; } = 10f;

    // Фон вьюпорта и сглаживание
    public float[] BackgroundColor { get; set; } = new float[] { 0.20f, 0.30f, 0.40f, 1f };
    public int MSAASamples { get; set; } = 4;

    // Небо (градиент)
    public bool SkyEnabled { get; set; } = true;
    public bool SkyboxEnabled { get; set; } = true;
    public string SkyboxId { get; set; } = "gradient";
    public float[] SkyTopColor { get; set; } = new float[] { 0.10f, 0.15f, 0.25f, 1f };
    public float[] SkyBottomColor { get; set; } = new float[] { 0.40f, 0.45f, 0.55f, 1f };

    // Тени
    public bool ShadowsEnabled { get; set; } = false;

    public Vector4 BackgroundColorVector => BackgroundColor is { Length: 4 }
        ? new Vector4(BackgroundColor[0], BackgroundColor[1], BackgroundColor[2], BackgroundColor[3])
        : new Vector4(0.2f, 0.3f, 0.4f, 1f);

    /// <summary>Допустимые значения MSAA: 1/2/4/8.</summary>
    public static int ClampSamples(int samples) => samples <= 1 ? 1 : samples <= 2 ? 2 : samples <= 4 ? 4 : 8;
}
