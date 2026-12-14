namespace Engine.Editor;

public class EditorWindowActions
{
    public Action? OnMinimize { get; set; }
    public Action? OnMaximize { get; set; }
    public Action? OnClose { get; set; }
    public Action? OnDragWindow { get; set; }
}
