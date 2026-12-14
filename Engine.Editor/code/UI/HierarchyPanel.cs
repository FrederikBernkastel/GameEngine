namespace Engine.Editor;

/// <summary>
/// Иерархия сцены: дерево объектов, выбор, создание/удаление/переименование.
/// </summary>
public sealed class HierarchyPanel
{
    private readonly EditorContext _context;
    private GameObject? _renaming;
    private string _renameBuffer = string.Empty;
    private bool _focusRename;
    private GameObject? _dragSource;

    public HierarchyPanel(EditorContext context) => _context = context;

    public void Draw()
    {
        ImGui.Begin("Hierarchy");

        if (ImGui.Button("Add +")) ImGui.OpenPopup("CreateMenu");
        ImGui.SameLine();
        bool hasSelection = _context.Selected != null;
        if (!hasSelection) ImGui.BeginDisabled();
        if (ImGui.Button("Delete")) _context.DeleteSelected();
        if (!hasSelection) ImGui.EndDisabled();

        if (ImGui.BeginPopup("CreateMenu"))
        {
            if (ImGui.MenuItem("Empty")) _context.CreateObject("GameObject");
            ImGui.Separator();
            if (ImGui.MenuItem("Cube")) _context.CreateObject("Cube", "cube");
            if (ImGui.MenuItem("Sphere")) _context.CreateObject("Sphere", "sphere");
            if (ImGui.MenuItem("Plane")) _context.CreateObject("Plane", "plane");
            if (ImGui.MenuItem("Cylinder")) _context.CreateObject("Cylinder", "cylinder");
            ImGui.EndPopup();
        }

        ImGui.Separator();

        foreach (var root in _context.Scene.GameObjects.Where(g => g.Parent == null).ToList())
            DrawNode(root);

        if (ImGui.IsMouseReleased(ImGuiMouseButton.Left))
            _dragSource = null;

        ImGui.End();
    }

    private void DrawNode(GameObject gameObject)
    {
        int id = gameObject.GetHashCode();

        if (_renaming == gameObject)
        {
            ImGui.SetNextItemWidth(-1);
            if (_focusRename)
            {
                ImGui.SetKeyboardFocusHere();
                _focusRename = false;
            }

            if (ImGui.InputText($"##rename{id}", ref _renameBuffer, 128, ImGuiInputTextFlags.EnterReturnsTrue))
            {
                _context.BeginEdit();
                gameObject.Name = _renameBuffer;
                _context.EndEdit();
                _renaming = null;
            }
            else if (ImGui.IsItemDeactivated())
            {
                _renaming = null;
            }
            return;
        }

        var children = gameObject.Children.ToList();
        ImGuiTreeNodeFlags flags = ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.SpanAvailWidth;
        if (ReferenceEquals(gameObject, _context.Selected)) flags |= ImGuiTreeNodeFlags.Selected;
        if (children.Count == 0) flags |= ImGuiTreeNodeFlags.Leaf;

        bool open = ImGui.TreeNodeEx($"{gameObject.Name}##{id}", flags);
        if (ImGui.IsItemClicked())
        {
            if (ImGui.GetIO().KeyCtrl) _context.SelectAdditive(gameObject);
            else _context.Selected = gameObject;
        }

        // Смена родителя перетаскиванием (по состоянию мыши, без ImGui payload).
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            _dragSource = gameObject;

        if (ImGui.IsItemHovered() && _dragSource != null && _dragSource != gameObject &&
            ImGui.IsMouseReleased(ImGuiMouseButton.Left))
            _context.Reparent(_dragSource, gameObject);

        if (ImGui.BeginPopupContextItem($"ctx{id}"))
        {
            if (ImGui.MenuItem("Rename"))
            {
                _renaming = gameObject;
                _renameBuffer = gameObject.Name;
                _focusRename = true;
            }
            if (ImGui.MenuItem("Add Child")) _context.CreateObject("GameObject", null, gameObject);
            if (_context.Selected is { } selected && selected != gameObject && ImGui.MenuItem("Move Selected Here"))
                _context.Reparent(selected, gameObject);
            if (gameObject.Parent != null && ImGui.MenuItem("Unparent"))
                _context.Reparent(gameObject, null);
            if (ImGui.MenuItem("Delete"))
            {
                _context.Selected = gameObject;
                _context.DeleteSelected();
            }
            ImGui.EndPopup();
        }

        if (open)
        {
            foreach (var child in children)
                DrawNode(child);
            ImGui.TreePop();
        }
    }
}
