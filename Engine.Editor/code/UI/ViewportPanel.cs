using System.Numerics;

namespace Engine.Editor;

public class ViewportPanel
{
    public IRenderTarget? RenderTarget { get; set; }
    public Vector2 CurrentSize { get; private set; } = new(1280, 720);

    public void Draw()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(0, 0));
        // Флаг NoBackground убирает серый фон ImGui, чтобы текстура заполняла всё
        ImGui.Begin("Viewport", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground);

        var avail = ImGui.GetContentRegionAvail();

        // Берем ровно то место, которое дал докинг (без полей)
        if (avail.X < 1) avail.X = 1;
        if (avail.Y < 1) avail.Y = 1;

        CurrentSize = avail;

        if (RenderTarget != null)
        {
            // Рисуем на весь доступный размер. Текстура будет растянута,
            // но мы исправим это матрицей проекции в SandboxApp.
            ImGui.Image(
                RenderTarget.NativeShaderResourceView,
                CurrentSize,
                new Vector2(0, 1), // Переворот по Y
                new Vector2(1, 0)
            );
        }
        else
        {
            ImGui.Text("No Render Target");
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }
}
