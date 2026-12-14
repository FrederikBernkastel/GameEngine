namespace Engine.Editor;

internal static class ImGuiContextBootstrapper
{
    public static unsafe void Setup()
    {
        ImGui.CreateContext();
        ImGui.StyleColorsDark();

        var io = ImGui.GetIO();
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
    }
}
