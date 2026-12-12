using System.Numerics;
using System.Runtime.InteropServices;

namespace Engine.Editor;

internal static unsafe class ImGuiDockBuilder
{
    [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl)]
    public static extern void igDockBuilderRemoveNode(uint nodeId);

    [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl)]
    public static extern void igDockBuilderAddNode(uint nodeId, ImGuiDockNodeFlags flags);

    [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl)]
    public static extern void igDockBuilderSetNodeSize(uint nodeId, Vector2 size);

    [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl)]
    public static extern uint igDockBuilderSplitNode(uint nodeId, ImGuiDir splitDir, float sizeRatio, out uint outIdAtDir, out uint outIdAtOppositeDir);

    [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl)]
    public static extern void igDockBuilderDockWindow(byte* windowName, uint nodeId);

    [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl)]
    public static extern void igDockBuilderFinish(uint nodeId);
}
