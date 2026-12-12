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
}
