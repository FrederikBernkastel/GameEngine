using System.Numerics;

namespace Engine.Editor;

public class ExitConfirmModal
{
    private bool _isOpen = false;

    public void Open() => _isOpen = true;

    /// <returns>True, если пользователь подтвердил выход.</returns>
    public bool Draw()
    {
        if (_isOpen)
        {
            ImGui.OpenPopup("Exit Confirmation");
            _isOpen = false;
        }

        bool result = false;
        bool isOpen = true;
        if (ImGui.BeginPopupModal("Exit Confirmation", ref isOpen, ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.Text("Are you sure you want to exit?");
            ImGui.Text("Any unsaved changes will be lost.");
            ImGui.Separator();

            if (ImGui.Button("Yes, Exit", new Vector2(120, 0)))
            {
                result = true;
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel", new Vector2(120, 0)))
            {
                ImGui.CloseCurrentPopup();
            }
            ImGui.EndPopup();
        }
        return result;
    }
}
