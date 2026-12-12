namespace Sandbox;

public sealed class SandboxUI
{
    private readonly IImGuiLayer _imgui;
    private readonly byte[] _inputBuffer = new byte[256];

    public SandboxUI(IImGuiLayer imgui)
    {
        _imgui = imgui;
    }

    public void Draw()
    {
        ImGui.Begin("Тест кириллицы");

        _imgui.PushLargeFont();
        ImGui.Text("Заголовок крупным шрифтом");
        _imgui.PopFont();

        ImGui.Text("Привет, мир! Это проверка шрифта.");
        ImGui.Text("Съешь же ещё этих мягких французских булок, да выпей чаю.");
        ImGui.Text("Проверка букв: Ёё Йй Ъъ Ыы Ьь Ээ Юю Яя");
        ImGui.InputText("Введите текст:", _inputBuffer, (uint)_inputBuffer.Length);
        ImGui.End();

        _imgui.ShowDemoWindow();
    }
}
