namespace Engine.Tests;

public class UndoStackTests
{
    private sealed class FakeCommand : IUndoCommand
    {
        public int UndoCount;
        public int RedoCount;
        public void Undo() => UndoCount++;
        public void Redo() => RedoCount++;
    }

    [Fact]
    public void Undo_Empty_DoesNothing()
    {
        var stack = new UndoStack();
        stack.Undo(); // не должно бросать
        Assert.False(stack.CanUndo);
        Assert.False(stack.CanRedo);
    }

    [Fact]
    public void PushUndo_CallsUndo_AndMovesToRedo()
    {
        var stack = new UndoStack();
        var command = new FakeCommand();

        stack.Push(command);
        Assert.True(stack.CanUndo);

        stack.Undo();

        Assert.Equal(1, command.UndoCount);
        Assert.False(stack.CanUndo);
        Assert.True(stack.CanRedo);
    }

    [Fact]
    public void Redo_CallsRedo_AndMovesBack()
    {
        var stack = new UndoStack();
        var command = new FakeCommand();

        stack.Push(command);
        stack.Undo();
        stack.Redo();

        Assert.Equal(1, command.RedoCount);
        Assert.True(stack.CanUndo);
        Assert.False(stack.CanRedo);
    }

    [Fact]
    public void Push_ClearsRedoHistory()
    {
        var stack = new UndoStack();
        stack.Push(new FakeCommand());
        stack.Undo();
        Assert.True(stack.CanRedo);

        stack.Push(new FakeCommand());
        Assert.False(stack.CanRedo);
    }
}
