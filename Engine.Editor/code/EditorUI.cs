using System.IO;
using System.Numerics;

namespace Engine.Editor;

public class EditorUI
{
    private bool _firstTime = true;
    private bool _wantQuit = false;

    public bool ShouldExit { get; private set; }
    public bool IsMaximized { get; set; }

    public Action? OnMinimize { get; set; }
    public Action? OnMaximize { get; set; }
    public Action? OnClose { get; set; }
    public Action? OnDragWindow { get; set; }

    private readonly ToastManager _toasts = new();
    private readonly ProjectBrowser _projectBrowser;

    private readonly EditorTitleBar _titleBar;
    private readonly EditorMenuBar _menuBar;
    private readonly StatusBar _statusBar;
    private readonly ConsolePanel _consolePanel;
    private readonly InspectorPanel _inspectorPanel;
    private readonly PreferencesWindow _preferencesWindow;
    private readonly ExitConfirmModal _exitModal;
    private readonly ViewportPanel _viewportPanel = new();

    public ViewportPanel ViewportPanel => _viewportPanel;

    public EditorUI()
    {
        _projectBrowser = new ProjectBrowser(Directory.GetCurrentDirectory());
        _titleBar = new EditorTitleBar();
        _menuBar = new EditorMenuBar();
        _statusBar = new StatusBar();
        _consolePanel = new ConsolePanel();
        _inspectorPanel = new InspectorPanel();
        _preferencesWindow = new PreferencesWindow(_toasts);
        _exitModal = new ExitConfirmModal();

        _titleBar.OnMinimize = () => OnMinimize?.Invoke();
        _titleBar.OnMaximize = () => OnMaximize?.Invoke();
        _titleBar.OnClose = () => OnClose?.Invoke();
        _titleBar.OnDragWindow = () => OnDragWindow?.Invoke();

        _menuBar.OnExit = () => _wantQuit = true;
        _menuBar.OnPreferences = () => _preferencesWindow.IsOpen = true;
        _menuBar.OnNewProject = () => { Logger.Info("New Project"); _statusBar.SetMessage("Project created"); };
        _menuBar.OnSaveProject = () => { Logger.Info("Save Project"); _statusBar.SetMessage("Project saved"); };
    }

    public void RequestExit() => _wantQuit = true;

    public void Draw(IImGuiLayer imgui, float deltaTime)
    {
        if (_wantQuit) { _exitModal.Open(); _wantQuit = false; }

        DrawDockspace(imgui);

        _titleBar.Draw(IsMaximized, SettingsManager.Current.ProjectName);
        _inspectorPanel.Draw();
        _consolePanel.Draw();
        _statusBar.Draw();
        _projectBrowser.Draw(imgui); // Передаем imgui сюда!
        _viewportPanel.Draw();

        _preferencesWindow.Draw(imgui);

        if (_exitModal.Draw()) ShouldExit = true;
        _toasts.Draw(deltaTime);
    }

    private unsafe void DrawDockspace(IImGuiLayer imgui)
    {
        var viewport = ImGui.GetMainViewport();
        var dockspaceSize = new Vector2(viewport.WorkSize.X, viewport.WorkSize.Y - 55);

        ImGui.SetNextWindowPos(new Vector2(viewport.WorkPos.X, viewport.WorkPos.Y + 30));
        ImGui.SetNextWindowSize(dockspaceSize);
        ImGui.SetNextWindowViewport(viewport.ID);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(0, 0));

        ImGuiWindowFlags windowFlags = ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoDocking |
                                       ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse |
                                       ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
                                       ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNavFocus;

        ImGui.Begin("DockSpace Host", windowFlags);
        ImGui.PopStyleVar(3);

        _menuBar.Draw();

        uint dockspaceId = (uint)ImGui.GetID("MainDockSpace");

        if (_firstTime)
        {
            _firstTime = false;
            ImGuiDockBuilder.igDockBuilderRemoveNode(dockspaceId);
            ImGuiDockBuilder.igDockBuilderAddNode(dockspaceId, (ImGuiDockNodeFlags)(1 << 10));
            ImGuiDockBuilder.igDockBuilderSetNodeSize(dockspaceId, dockspaceSize);

            uint dockBottom = ImGuiDockBuilder.igDockBuilderSplitNode(dockspaceId, ImGuiDir.Down, 0.30f, out _, out uint dockTop);
            uint dockLeft = ImGuiDockBuilder.igDockBuilderSplitNode(dockTop, ImGuiDir.Left, 0.20f, out _, out uint dockCenterRight);
            uint dockRight = ImGuiDockBuilder.igDockBuilderSplitNode(dockCenterRight, ImGuiDir.Right, 0.25f, out _, out uint dockCenter);

            fixed (byte* consoleName = System.Text.Encoding.UTF8.GetBytes("Console\0"))
                ImGuiDockBuilder.igDockBuilderDockWindow(consoleName, dockBottom);

            fixed (byte* projectName = System.Text.Encoding.UTF8.GetBytes("Project\0"))
                ImGuiDockBuilder.igDockBuilderDockWindow(projectName, dockLeft);

            fixed (byte* inspectorName = System.Text.Encoding.UTF8.GetBytes("Inspector\0"))
                ImGuiDockBuilder.igDockBuilderDockWindow(inspectorName, dockRight);

            fixed (byte* viewportName = System.Text.Encoding.UTF8.GetBytes("Viewport\0"))
                ImGuiDockBuilder.igDockBuilderDockWindow(viewportName, dockCenter);

            ImGuiDockBuilder.igDockBuilderFinish(dockspaceId);
        }

        ImGui.DockSpace(dockspaceId, new Vector2(0, 0), ImGuiDockNodeFlags.PassthruCentralNode);
        ImGui.End();
    }
}
