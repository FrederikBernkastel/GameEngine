using System.Numerics;

namespace Engine.Editor;

public class EditorLayout
{
    private bool _firstTime = true;

    public unsafe void Draw(IImGuiLayer imgui, Action drawMenuBar)
    {
        var viewport = ImGui.GetMainViewport();
        var dockspaceSize = new Vector2(viewport.WorkSize.X, viewport.WorkSize.Y - 55);

        ImGui.SetNextWindowPos(new Vector2(viewport.WorkPos.X, viewport.WorkPos.Y + 30));
        ImGui.SetNextWindowSize(dockspaceSize);
        ImGui.SetNextWindowViewport(viewport.ID);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0.0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(0, 0));

        ImGuiWindowFlags flags = ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoDocking |
                                 ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse |
                                 ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
                                 ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNavFocus;

        ImGui.Begin("DockSpace Host", flags);
        ImGui.PopStyleVar(3);

        drawMenuBar();

        uint dockspaceId = (uint)ImGui.GetID("MainDockSpace");

        if (_firstTime)
        {
            _firstTime = false;
            ImGuiDockBuilder.igDockBuilderRemoveNode(dockspaceId);
            ImGuiDockBuilder.igDockBuilderAddNode(dockspaceId, (ImGuiDockNodeFlags)(1 << 10));
            ImGuiDockBuilder.igDockBuilderSetNodeSize(dockspaceId, dockspaceSize);

            uint dockBottom = ImGuiDockBuilder.igDockBuilderSplitNode(dockspaceId, ImGuiDir.Down, 0.28f, out _, out uint dockTop);
            uint dockLeft = ImGuiDockBuilder.igDockBuilderSplitNode(dockTop, ImGuiDir.Left, 0.24f, out _, out uint dockCenterRight);
            uint dockLeftTop = ImGuiDockBuilder.igDockBuilderSplitNode(dockLeft, ImGuiDir.Up, 0.5f, out _, out uint dockLeftBottom);
            uint dockRight = ImGuiDockBuilder.igDockBuilderSplitNode(dockCenterRight, ImGuiDir.Right, 0.28f, out _, out uint dockCenter);

            fixed (byte* c = System.Text.Encoding.UTF8.GetBytes("Console\0")) ImGuiDockBuilder.igDockBuilderDockWindow(c, dockBottom);
            fixed (byte* h = System.Text.Encoding.UTF8.GetBytes("Hierarchy\0")) ImGuiDockBuilder.igDockBuilderDockWindow(h, dockLeftTop);
            fixed (byte* p = System.Text.Encoding.UTF8.GetBytes("Project\0")) ImGuiDockBuilder.igDockBuilderDockWindow(p, dockLeftBottom);
            fixed (byte* i = System.Text.Encoding.UTF8.GetBytes("Inspector\0")) ImGuiDockBuilder.igDockBuilderDockWindow(i, dockRight);
            fixed (byte* v = System.Text.Encoding.UTF8.GetBytes("Viewport\0")) ImGuiDockBuilder.igDockBuilderDockWindow(v, dockCenter);

            ImGuiDockBuilder.igDockBuilderFinish(dockspaceId);
        }

        ImGui.DockSpace(dockspaceId, new Vector2(0, 0), ImGuiDockNodeFlags.PassthruCentralNode);
        ImGui.End();
    }
}
