using System.Runtime.InteropServices;

namespace Engine.Rendering;

/// <summary>
/// Кадровые константы (камера + свет) для forward-рендера.
/// Все поля — float4: так cbuffer в HLSL упаковывается без сюрпризов.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FrameConstants
{
    public Vector4 CameraPosition; // xyz = позиция камеры
    public Vector4 LightDirection; // xyz = направление, куда светит свет (нормализовано)
    public Vector4 LightColor;     // rgb = цвет света * интенсивность
    public Vector4 AmbientColor;   // rgb = фоновый свет
    public Vector4 SkyTop;         // цвет неба сверху
    public Vector4 SkyBottom;      // цвет неба снизу

    public Matrix4x4 LightViewProj;   // матрица света (shadow map)
    public Vector4 ShadowParams;      // x = включены тени, y = bias
    public Matrix4x4 SkyViewProj;     // view без переноса * proj (для кубического скайбокса)
}
