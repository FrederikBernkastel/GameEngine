namespace Engine.Editor;

public class EditorUI
{
    private const string ScenePath = "scene.json";

    private bool _wantQuit = false;
    private float _fps;

    public bool ShouldExit { get; private set; }
    public bool IsMaximized { get; set; }

    public EditorWindowActions WindowActions { get; } = new();
    public EditorContext Context { get; } = new();

    private readonly ToastManager _toasts = new();
    private readonly ProjectBrowser _projectBrowser;
    private readonly EditorLayout _layout = new();

    private readonly EditorTitleBar _titleBar;
    private readonly EditorMenuBar _menuBar;
    private readonly StatusBar _statusBar;
    private readonly ConsolePanel _consolePanel;
    private readonly InspectorPanel _inspectorPanel;
    private readonly HierarchyPanel _hierarchyPanel;
    private readonly PreferencesWindow _preferencesWindow;
    private readonly ExitConfirmModal _exitModal;
    private readonly ViewportPanel _viewportPanel;
    private readonly FilePicker _filePicker = new();
    private Action<string>? _filePickerAction;

    public ViewportPanel ViewportPanel => _viewportPanel;

    public EditorUI()
    {
        _projectBrowser = new ProjectBrowser(System.IO.Directory.GetCurrentDirectory());
        _titleBar = new EditorTitleBar();
        _menuBar = new EditorMenuBar();
        _statusBar = new StatusBar();
        _consolePanel = new ConsolePanel();
        _inspectorPanel = new InspectorPanel(Context);
        _hierarchyPanel = new HierarchyPanel(Context);
        _viewportPanel = new ViewportPanel(Context);
        _preferencesWindow = new PreferencesWindow(_toasts);
        _exitModal = new ExitConfirmModal();

        _titleBar.OnMinimize = () => WindowActions.OnMinimize?.Invoke();
        _titleBar.OnMaximize = () => WindowActions.OnMaximize?.Invoke();
        _titleBar.OnClose = () => WindowActions.OnClose?.Invoke();
        _titleBar.OnDragWindow = () => WindowActions.OnDragWindow?.Invoke();

        _menuBar.OnExit = () => _wantQuit = true;
        _menuBar.OnPreferences = () => _preferencesWindow.IsOpen = true;
        _menuBar.OnNewScene = () => { Context.NewScene(); Logger.Info("New scene created."); };
        _menuBar.OnSaveScene = SaveScene;
        _menuBar.OnLoadScene = LoadScene;
        _menuBar.OnUndo = () => Context.Undo.Undo();
        _menuBar.OnRedo = () => Context.Undo.Redo();
        _menuBar.OnCreateObject = CreateFromMenu;
        _menuBar.OnDeleteSelected = () => Context.DeleteSelected();
        _menuBar.OnImportObj = () => { _filePicker.AllowedExtensions = new[] { ".obj" }; _filePickerAction = ImportObj; _filePicker.Open(); };
        _menuBar.OnOpenScene = () => { _filePicker.AllowedExtensions = new[] { ".json" }; _filePickerAction = OpenScene; _filePicker.Open(); };
        _menuBar.OnImportTexture = () => { _filePicker.AllowedExtensions = new[] { ".bmp", ".tga", ".png" }; _filePickerAction = ImportTexture; _filePicker.Open(); };
        _menuBar.OnImportGltf = () => { _filePicker.AllowedExtensions = new[] { ".gltf" }; _filePickerAction = ImportGltf; _filePicker.Open(); };
        _menuBar.OnImportSkybox = () => { _filePicker.AllowedExtensions = new[] { ".bmp", ".tga", ".png" }; _filePickerAction = ImportSkybox; _filePicker.Open(); };
        _menuBar.OnNewProject = () => { Context.NewScene(); Logger.Info("New project created."); };
        _menuBar.CanUndo = () => Context.Undo.CanUndo;
        _menuBar.CanRedo = () => Context.Undo.CanRedo;

        ApplyCameraSettings();
    }

    public void RequestExit() => _wantQuit = true;

    private void ApplyCameraSettings()
    {
        var settings = SettingsManager.Current;
        var p = settings.EditorCameraPosition;
        if (p is { Length: 3 })
            Context.Camera.Position = new Vector3(p[0], p[1], p[2]);
        Context.Camera.Yaw = settings.EditorCameraYaw;
        Context.Camera.Pitch = settings.EditorCameraPitch;
        Context.Camera.Distance = settings.EditorCameraDistance;
    }

    public void PersistCamera()
    {
        var settings = SettingsManager.Current;
        var p = Context.Camera.Position;
        settings.EditorCameraPosition = new[] { p.X, p.Y, p.Z };
        settings.EditorCameraYaw = Context.Camera.Yaw;
        settings.EditorCameraPitch = Context.Camera.Pitch;
        settings.EditorCameraDistance = Context.Camera.Distance;
    }

    private void ImportObj(string path)
    {
        var data = ObjLoader.Load(path);
        if (data == null)
        {
            Logger.Warning($"OBJ не загружен: {path}");
            return;
        }

        string id = "obj:" + System.IO.Path.GetFileName(path);
        MeshLibrary.Register(id, data);
        Context.ImportMesh(System.IO.Path.GetFileNameWithoutExtension(path), id);
        Logger.Info($"Импортирован OBJ: {path}");
    }

    private void OpenScene(string path)
    {
        try
        {
            Context.ReplaceScene(System.IO.File.ReadAllText(path));
            Logger.Info($"Сцена открыта: {path}");
        }
        catch (Exception ex)
        {
            Logger.Error($"Не удалось открыть сцену: {ex.Message}");
        }
    }

    private void ImportGltf(string path)
    {
        var data = GltfLoader.Load(path);
        if (data == null)
        {
            Logger.Warning($"glTF не загружен: {path}");
            return;
        }

        string id = "gltf:" + System.IO.Path.GetFileName(path);
        MeshLibrary.Register(id, data);
        Context.ImportMesh(System.IO.Path.GetFileNameWithoutExtension(path), id);
        Logger.Info($"Импортирован glTF: {path}");
    }

    private void ImportSkybox(string path)
    {
        string? directory = System.IO.Path.GetDirectoryName(path);
        var data = directory == null ? null : SkyboxLoader.LoadFromDirectory(directory);
        if (data == null)
        {
            Logger.Warning($"Скайбокс не загружен (нужны 6 файлов px/nx/py/ny/pz/nz): {directory}");
            return;
        }

        string id = "sky:" + System.IO.Path.GetFileName(directory);
        SkyboxLibrary.Register(id, data);
        SettingsManager.Current.SkyboxId = id;
        SettingsManager.Current.SkyEnabled = true;
        SettingsManager.Current.SkyboxEnabled = true;
        Logger.Info($"Импортирован скайбокс: {directory}");
    }

    private void ImportTexture(string path)
    {
        var data = ImageLoader.Load(path);
        if (data == null)
        {
            Logger.Warning($"Текстура не загружена: {path}");
            return;
        }

        string id = "tex:" + System.IO.Path.GetFileName(path);
        TextureLibrary.Register(id, data);

        if (Context.Selected?.GetComponent<MeshRendererComponent>() is { } meshRenderer)
        {
            Context.BeginEdit();
            meshRenderer.TextureId = id;
            Context.EndEdit();
        }

        Logger.Info($"Импортирована текстура: {path}");
    }

    private void CreateFromMenu(string? meshId)
    {
        if (meshId == null)
        {
            Context.CreateObject("GameObject");
            return;
        }

        string name = char.ToUpper(meshId[0]) + meshId[1..];
        Context.CreateObject(name, meshId);
    }

    private void SaveScene()
    {
        try
        {
            System.IO.File.WriteAllText(ScenePath, SceneSerializer.Save(Context.Scene));
            Logger.Info($"Scene saved to {ScenePath}.");
        }
        catch (Exception ex)
        {
            Logger.Error($"Scene save failed: {ex.Message}");
        }
    }

    private void LoadScene()
    {
        try
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                Logger.Warning($"{ScenePath} not found.");
                return;
            }

            Context.ReplaceScene(System.IO.File.ReadAllText(ScenePath));
            Logger.Info("Scene loaded.");
        }
        catch (Exception ex)
        {
            Logger.Error($"Scene load failed: {ex.Message}");
        }
    }

    public void Draw(IImGuiLayer imgui, float deltaTime)
    {
        if (_wantQuit) { _exitModal.Open(); _wantQuit = false; }

        Context.Update(deltaTime);
        UpdateStats(deltaTime);
        HandleShortcuts();

        _layout.Draw(imgui, () => _menuBar.Draw());

        _titleBar.Draw(IsMaximized, SettingsManager.Current.ProjectName);
        _hierarchyPanel.Draw();
        _inspectorPanel.Draw();
        _consolePanel.Draw();
        _statusBar.Draw();
        _projectBrowser.Draw(imgui);
        _viewportPanel.Draw(deltaTime);

        _preferencesWindow.Draw(imgui);
        _filePicker.Draw(path => _filePickerAction?.Invoke(path));

        if (_exitModal.Draw()) ShouldExit = true;
        _toasts.Draw(deltaTime);
    }

    private void UpdateStats(float deltaTime)
    {
        if (deltaTime > 0.0001f)
        {
            float instant = 1f / deltaTime;
            _fps = _fps <= 0f ? instant : _fps * 0.9f + instant * 0.1f;
        }

        _viewportPanel.Fps = _fps;
        _statusBar.SetStats($"{_fps:0} FPS | objects: {Context.Scene.GameObjects.Count} | draws: {Context.DrawCalls} | tris: {Context.Triangles}");
    }

    private void HandleShortcuts()
    {
        var io = ImGui.GetIO();
        if (io.WantTextInput)
            return;

        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Z)) Context.Undo.Undo();
        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Y)) Context.Undo.Redo();
        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.S)) SaveScene();
        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.D)) Context.DuplicateSelected();
        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.C)) Context.CopySelected();
        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.V)) Context.Paste();
        if (ImGui.IsKeyPressed(ImGuiKey.Delete)) Context.DeleteSelected();
    }
}
