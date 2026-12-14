using System.Runtime.InteropServices;

namespace Engine.Rendering;

/// <summary>
/// Формат вершины меша: позиция, нормаль, UV и цвет.
/// Раскладка (stride = 44 байта):
///   offset 0  — POSITION (R32G32B32_Float)
///   offset 12 — NORMAL   (R32G32B32_Float)
///   offset 24 — TEXCOORD (R32G32_Float)
///   offset 32 — COLOR    (R32G32B32_Float)
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vertex
{
    public Vector3 Position;
    public Vector3 Normal;
    public Vector2 TexCoord;
    public Vector3 Color;

    public Vertex(Vector3 position, Vector3 normal, Vector2 texCoord, Vector3 color)
    {
        Position = position;
        Normal = normal;
        TexCoord = texCoord;
        Color = color;
    }
}
