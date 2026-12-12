using System.Numerics;

namespace Engine.Editor;

public class ToastManager
{
    private record Toast(string Message, LogLevel Level, float TimeLeft);
    private readonly List<Toast> _toasts = new();

    public void Show(string message, LogLevel level = LogLevel.Info, float duration = 3.0f)
    {
        _toasts.Add(new Toast(message, level, duration));
    }

    public void Draw(float deltaTime)
    {
        for (int i = _toasts.Count - 1; i >= 0; i--)
        {
            var t = _toasts[i];
            var newTimeLeft = t.TimeLeft - deltaTime;

            if (newTimeLeft <= 0) { _toasts.RemoveAt(i); continue; }
            _toasts[i] = t with { TimeLeft = newTimeLeft };
        }

        var viewport = ImGui.GetMainViewport();
        float yOffset = 40;

        for (int i = 0; i < _toasts.Count; i++)
        {
            var t = _toasts[i];
            float alpha = Math.Clamp(t.TimeLeft / 0.5f, 0f, 1f);

            ImGui.SetNextWindowBgAlpha(alpha * 0.9f);
            ImGui.SetNextWindowPos(new Vector2(viewport.WorkPos.X + viewport.WorkSize.X - 20, viewport.WorkPos.Y + viewport.WorkSize.Y - yOffset), ImGuiCond.Always, new Vector2(1, 1));

            ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize |
                                     ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
                                     ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove;

            if (ImGui.Begin($"##Toast{i}", flags))
            {
                Vector4 color = t.Level switch
                {
                    LogLevel.Warning => new Vector4(1.0f, 0.8f, 0.2f, alpha),
                    LogLevel.Error => new Vector4(1.0f, 0.3f, 0.3f, alpha),
                    _ => new Vector4(0.9f, 0.9f, 0.9f, alpha)
                };
                ImGui.PushStyleColor(ImGuiCol.Text, color);
                ImGui.Text(t.Message);
                ImGui.PopStyleColor();
            }
            ImGui.End();
            yOffset += 40;
        }
    }
}
