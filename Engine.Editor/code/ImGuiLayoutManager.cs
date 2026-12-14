using System.Runtime.InteropServices;

namespace Engine.Editor;

internal sealed class ImGuiLayoutManager : IDisposable
{
    private nint _iniFilenamePtr = 0;

    public unsafe void SetLayoutSaving(bool enable)
    {
        var io = ImGui.GetIO();
        if (enable)
        {
            if (_iniFilenamePtr == 0)
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes("imgui.ini\0");
                _iniFilenamePtr = Marshal.AllocHGlobal(bytes.Length);
                Marshal.Copy(bytes, 0, _iniFilenamePtr, bytes.Length);
            }
            io.NativePtr->IniFilename = (byte*)_iniFilenamePtr;
        }
        else
        {
            io.NativePtr->IniFilename = null;
        }
    }

    public void Dispose()
    {
        if (_iniFilenamePtr != 0) Marshal.FreeHGlobal(_iniFilenamePtr);
    }
}
