namespace Engine.Editor;

public interface IUndoCommand
{
    void Undo();
    void Redo();
}

/// <summary>
/// Стек Undo/Redo. Команды добавляются уже применёнными (Push не выполняет действие).
/// </summary>
public sealed class UndoStack
{
    private readonly List<IUndoCommand> _undo = new();
    private readonly List<IUndoCommand> _redo = new();

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Push(IUndoCommand command)
    {
        _undo.Add(command);
        _redo.Clear();
    }

    public void Undo()
    {
        if (_undo.Count == 0)
            return;

        var command = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        command.Undo();
        _redo.Add(command);
    }

    public void Redo()
    {
        if (_redo.Count == 0)
            return;

        var command = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        command.Redo();
        _undo.Add(command);
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }
}
