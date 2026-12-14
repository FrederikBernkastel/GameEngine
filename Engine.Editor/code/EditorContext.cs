namespace Engine.Editor;

public enum ViewMode
{
    Scene,
    Game
}

/// <summary>Режим гизмо (как в Unity: W/E/R).</summary>
public enum GizmoMode
{
    Translate,
    Rotate,
    Scale
}

/// <summary>Пространство осей гизмо (как в Unity: X — переключение).</summary>
public enum GizmoSpace
{
    World,
    Local
}

/// <summary>Состояние воспроизведения сцены.</summary>
public enum PlayState
{
    Stopped,
    Playing,
    Paused
}

/// <summary>
/// Общее состояние редактора: сцена, выделение, редакторская камера, режим вида и undo-стек.
/// Операции создания/удаления и правки свойств проходят через контекст и попадают в undo.
/// </summary>
public sealed class EditorContext
{
    private string? _pendingBefore;
    private string? _playSnapshot;
    private string? _clipboardJson;
    private string? _clipboardName;
    private readonly List<GameObject> _selection = new();

    public Scene Scene { get; private set; } = new();
    public EditorCamera Camera { get; } = new();
    public UndoStack Undo { get; } = new();
    public GameObject? Selected
    {
        get => _selection.Count > 0 ? _selection[^1] : null;
        set
        {
            _selection.Clear();
            if (value != null)
                _selection.Add(value);
        }
    }

    /// <summary>Текущее выделение (последний добавленный — «первичный»).</summary>
    public IReadOnlyList<GameObject> Selection => _selection;

    /// <summary>Добавить объект к выделению (Ctrl+клик).</summary>
    public void SelectAdditive(GameObject gameObject)
    {
        if (!_selection.Contains(gameObject))
            _selection.Add(gameObject);
    }

    public void ClearSelection() => _selection.Clear();
    public ViewMode ViewMode { get; set; } = ViewMode.Scene;
    public PlayState PlayState { get; private set; } = PlayState.Stopped;
    public GizmoMode GizmoMode { get; set; } = GizmoMode.Translate;
    public GizmoSpace GizmoSpace { get; set; } = GizmoSpace.World;
    public bool SnapEnabled { get; set; }
    public bool Wireframe { get; set; }

    /// <summary>Статистика последнего кадра (заполняется рендерером).</summary>
    public int DrawCalls { get; set; }
    public int Triangles { get; set; }

    /// <summary>Запрос на смену MSAA в рантайме (-1 — нет запроса). Обрабатывается хостом.</summary>
    public int RequestedMSAASamples { get; private set; } = -1;
    public void RequestMSAAChange(int samples) => RequestedMSAASamples = samples;
    public void ClearMSAARequest() => RequestedMSAASamples = -1;

    public (Matrix4x4 view, Matrix4x4 projection, Vector3 position) GetCameraMatrices(float aspect)
    {
        if (ViewMode == ViewMode.Game && Scene.ActiveCamera is { } camera)
            return (camera.GetView(), camera.GetProjection(aspect), camera.Owner.Transform.Position);

        return (Camera.GetView(), Camera.GetProjection(aspect), Camera.Eye);
    }

    public GameObject CreateObject(string name, string? meshId = null, GameObject? parent = null)
    {
        string before = SceneSerializer.Save(Scene);
        var gameObject = Scene.CreateGameObject(name, parent);
        if (!string.IsNullOrEmpty(meshId))
            gameObject.AddComponent<MeshRendererComponent>().MeshId = meshId;

        Commit(before);
        Selected = gameObject;
        return gameObject;
    }

    public void DeleteSelected()
    {
        if (_selection.Count == 0)
            return;

        string before = SceneSerializer.Save(Scene);
        foreach (var gameObject in _selection.ToList())
            Scene.Destroy(gameObject);

        Commit(before);
        _selection.Clear();
    }

    public GameObject ImportMesh(string name, string meshId)
    {
        string before = SceneSerializer.Save(Scene);
        var gameObject = Scene.CreateGameObject(name);
        gameObject.AddComponent<MeshRendererComponent>().MeshId = meshId;
        Commit(before);
        Selected = gameObject;
        return gameObject;
    }

    /// <summary>Начать воспроизведение: снимок сцены для Stop, вид переключается на Game.</summary>
    public void Play()
    {
        if (PlayState != PlayState.Stopped)
            return;

        _playSnapshot = SceneSerializer.Save(Scene);
        PlayState = PlayState.Playing;
        ViewMode = ViewMode.Game;
    }

    public void Pause()
    {
        if (PlayState == PlayState.Playing)
            PlayState = PlayState.Paused;
    }

    /// <summary>Остановить и восстановить сцену из снимка.</summary>
    public void Stop()
    {
        if (PlayState == PlayState.Stopped)
            return;

        if (_playSnapshot != null)
            ReplaceScene(_playSnapshot);

        _playSnapshot = null;
        PlayState = PlayState.Stopped;
        ViewMode = ViewMode.Scene;
    }

    /// <summary>Вызывается каждый кадр: обновляет сцену, если идёт воспроизведение.</summary>
    public void Update(float deltaTime)
    {
        if (PlayState == PlayState.Playing)
            Scene.Update(deltaTime);
    }

    /// <summary>Дублирует выделенные объекты (с поддеревом; к имени добавляется «(Copy)»).</summary>
    public GameObject? DuplicateSelected()
    {
        if (_selection.Count == 0)
            return null;

        string before = SceneSerializer.Save(Scene);
        var clones = new List<GameObject>();
        foreach (var source in _selection.ToList())
            clones.Add(CloneObject(source, source.Parent));

        Commit(before);

        _selection.Clear();
        _selection.AddRange(clones);
        return clones.Count > 0 ? clones[^1] : null;
    }

    /// <summary>Копирует выделенное поддерево в буфер.</summary>
    public void CopySelected()
    {
        if (Selected is not { } source)
            return;

        _clipboardJson = SceneSerializer.Save(Scene);
        _clipboardName = source.Name;
    }

    /// <summary>Вставляет скопированное поддерево в текущую сцену (в корень).</summary>
    public GameObject? Paste()
    {
        if (_clipboardJson == null || _clipboardName == null)
            return null;

        var templateScene = SceneSerializer.Load(_clipboardJson);
        var template = templateScene.GameObjects.FirstOrDefault(g => g.Name == _clipboardName);
        if (template == null)
            return null;

        string before = SceneSerializer.Save(Scene);
        var clone = CloneObject(template, null);
        Commit(before);
        Selected = clone;
        return clone;
    }

    /// <summary>Переподчинить объект другому (или в корень при parent == null).</summary>
    public bool Reparent(GameObject child, GameObject? parent)
    {
        if (parent == child)
            return false;

        // запрет циклов: родителем не может стать потомок
        for (var p = parent; p != null; p = p.Parent)
            if (p == child)
                return false;

        if (child.Parent == parent)
            return false;

        string before = SceneSerializer.Save(Scene);
        child.Transform.SetParent(parent?.Transform);
        Commit(before);
        return true;
    }

    /// <summary>Кадрировать всю сцену (по мировым габаритам объектов с мешами).</summary>
    public void FrameAll()
    {
        Bounds? bounds = null;
        foreach (var gameObject in Scene.GameObjects)
        {
            if (!gameObject.Active)
                continue;

            var renderer = gameObject.GetComponent<MeshRendererComponent>();
            if (renderer == null || !renderer.Visible)
                continue;

            var data = MeshLibrary.Get(renderer.MeshId);
            if (data == null)
                continue;

            var world = data.MeshBounds.Transform(gameObject.Transform.WorldMatrix);
            bounds = bounds == null ? world : Bounds.Union(bounds.Value, world);
        }

        if (bounds is { } box)
        {
            var center = (box.Min + box.Max) * 0.5f;
            float radius = MathF.Max(1f, (box.Max - box.Min).Length() * 0.5f);
            Camera.Frame(center, radius);
        }
    }

    private GameObject CloneObject(GameObject source, GameObject? parent)
    {
        var clone = Scene.CreateGameObject(source.Name + " (Copy)", parent);
        clone.Active = source.Active;
        clone.Transform.Position = source.Transform.Position;
        clone.Transform.Rotation = source.Transform.Rotation;
        clone.Transform.Scale = source.Transform.Scale;

        foreach (var component in source.Components)
        {
            switch (component)
            {
                case MeshRendererComponent mesh:
                {
                    var copy = clone.AddComponent<MeshRendererComponent>();
                    copy.MeshId = mesh.MeshId;
                    copy.MaterialId = mesh.MaterialId;
                    copy.TextureId = mesh.TextureId;
                    copy.Visible = mesh.Visible;
                    copy.Color = mesh.Color;
                    break;
                }
                case CameraComponent camera:
                {
                    var copy = clone.AddComponent<CameraComponent>();
                    copy.Fov = camera.Fov;
                    copy.Near = camera.Near;
                    copy.Far = camera.Far;
                    copy.IsMain = camera.IsMain;
                    break;
                }
                case LightComponent light:
                {
                    var copy = clone.AddComponent<LightComponent>();
                    copy.Type = light.Type;
                    copy.Color = light.Color;
                    copy.Intensity = light.Intensity;
                    break;
                }
            }
        }

        foreach (var child in source.Children.ToList())
            CloneObject(child, clone);

        return clone;
    }

    /// <summary>Начать правку свойства (снимок для undo берётся один раз).</summary>
    public void BeginEdit() => _pendingBefore ??= SceneSerializer.Save(Scene);

    /// <summary>Завершить правку — если сцена изменилась, отправить команду в undo.</summary>
    public void EndEdit()
    {
        if (_pendingBefore == null)
            return;

        Commit(_pendingBefore);
        _pendingBefore = null;
    }

    public void ReplaceScene(string json)
    {
        string? selectedName = Selected?.Name;
        Scene = SceneSerializer.Load(json);
        Selected = selectedName == null ? null : Scene.GameObjects.FirstOrDefault(g => g.Name == selectedName);
    }

    public void NewScene()
    {
        Scene = new Scene();
        Selected = null;
        Undo.Clear();
    }

    private void Commit(string before)
    {
        var after = SceneSerializer.Save(Scene);
        if (after != before)
            Undo.Push(new SceneSnapshotCommand(this, before, after));
    }
}

internal sealed class SceneSnapshotCommand : IUndoCommand
{
    private readonly EditorContext _context;
    private readonly string _before;
    private readonly string _after;

    public SceneSnapshotCommand(EditorContext context, string before, string after)
    {
        _context = context;
        _before = before;
        _after = after;
    }

    public void Undo() => _context.ReplaceScene(_before);

    public void Redo() => _context.ReplaceScene(_after);
}
