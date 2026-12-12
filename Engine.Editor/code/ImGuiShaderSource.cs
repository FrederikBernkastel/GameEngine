namespace Engine.Editor;

internal static class ImGuiShaderSource
{
    public const string Vertex = @"
        cbuffer vertexBuffer : register(b0)
        {
            float4x4 ProjectionMatrix;
        };
        struct VS_INPUT
        {
            float2 pos : POSITION;
            float2 uv  : TEXCOORD0;
            float4 col : COLOR0;
        };
        struct PS_INPUT
        {
            float4 pos : SV_POSITION;
            float2 uv  : TEXCOORD0;
            float4 col : COLOR0;
        };
        PS_INPUT main(VS_INPUT input)
        {
            PS_INPUT output;
            output.pos = mul( ProjectionMatrix, float4(input.pos.xy, 0.f, 1.f));
            output.uv  = input.uv;
            output.col = input.col;
            return output;
        }";

    public const string Pixel = @"
        sampler sampler0;
        Texture2D texture0;
        struct PS_INPUT
        {
            float4 pos : SV_POSITION;
            float2 uv  : TEXCOORD0;
            float4 col : COLOR0;
        };
        float4 main(PS_INPUT input) : SV_Target
        {
            float4 out_col = input.col * texture0.Sample(sampler0, input.uv);
            return out_col;
        }";
}
