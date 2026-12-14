using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.D3DCompiler;

namespace Engine.Rendering.D3D11;

/// <summary>
/// Рендер мешей средствами D3D11. Depth-буфер принадлежит рендер-таргету (см. <see cref="D3D11RenderTarget"/>).
/// Forward-освещение: ambient + directional (Ламберт) на основе мировой нормали.
/// Матрицы row-major, mul(vector, matrix).
/// </summary>
public sealed class D3D11MeshRenderer : IMeshRenderer
{
    private readonly ID3D11Device _device;
    private readonly ID3D11DeviceContext _context;

    private ID3D11VertexShader _vs = null!;
    private ID3D11PixelShader _ps = null!;
    private ID3D11InputLayout _layout = null!;
    private ID3D11Buffer _cb = null!;
    private ID3D11Buffer _frameCb = null!;
    private ID3D11DepthStencilState _depthState = null!;
    private ID3D11DepthStencilState _lineDepthState = null!;
    private ID3D11DepthStencilState _skyDepthState = null!;
    private ID3D11VertexShader _skyVs = null!;
    private ID3D11PixelShader _skyPs = null!;
    private ID3D11VertexShader _shadowVs = null!;
    private ID3D11PixelShader _shadowPs = null!;
    private ID3D11VertexShader _skyboxVs = null!;
    private ID3D11PixelShader _skyboxPs = null!;
    private ID3D11Buffer _shadowCb = null!;
    private Matrix4x4 _shadowLightViewProj;

    private const int ShadowSize = 2048;
    private ID3D11Texture2D? _shadowMap;
    private ID3D11RenderTargetView? _shadowRtv;
    private ID3D11ShaderResourceView? _shadowSrv;
    private ID3D11Texture2D? _shadowDepth;
    private ID3D11DepthStencilView? _shadowDsv;
    private ID3D11RasterizerState _rasterizerState = null!;
    private ID3D11RasterizerState _wireframeRasterizerState = null!;
    private ID3D11SamplerState _sampler = null!;
    private D3D11Texture _defaultTexture = null!;
    private bool _disposed;

    public bool Wireframe { get; set; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ObjectBuffer
    {
        public Matrix4x4 World;
        public Matrix4x4 ViewProjection;
        public Vector4 Albedo;
    }

    public D3D11MeshRenderer(ID3D11Device device, ID3D11DeviceContext context)
    {
        _device = device;
        _context = context;
        Initialize();
    }

    private void Initialize()
    {
        string vsSource = @"
            cbuffer ObjectBuffer : register(b0) {
                row_major float4x4 world;
                row_major float4x4 viewProj;
                float4 albedo;
            };
            struct VS_INPUT { float3 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD; float3 col : COLOR; };
            struct PS_INPUT { float4 pos : SV_POSITION; float3 worldNormal : NORMAL; float2 uv : TEXCOORD; float3 col : COLOR; float3 worldPos : TEXCOORD1; };
            PS_INPUT main(VS_INPUT input) {
                PS_INPUT output;
                float4 worldPos = mul(float4(input.pos, 1.0f), world);
                output.pos = mul(worldPos, viewProj);
                output.worldNormal = mul(input.normal, (float3x3)world);
                output.uv = input.uv;
                output.col = input.col;
                output.worldPos = worldPos.xyz;
                return output;
            }";

        string psSource = @"
            Texture2D tex : register(t0);
            Texture2D shadowMap : register(t1);
            SamplerState samp : register(s0);
            cbuffer ObjectBuffer : register(b0) {
                row_major float4x4 world;
                row_major float4x4 viewProj;
                float4 albedo;
            };
            cbuffer FrameBuffer : register(b1) {
                float4 cameraPos;
                float4 lightDir;
                float4 lightColor;
                float4 ambientColor;
                float4 skyTop;
                float4 skyBottom;
                row_major float4x4 lightViewProj;
                float4 shadowParams;
            };
            struct PS_INPUT { float4 pos : SV_POSITION; float3 worldNormal : NORMAL; float2 uv : TEXCOORD; float3 col : COLOR; float3 worldPos : TEXCOORD1; };
            float4 main(PS_INPUT input) : SV_Target {
                float3 n = normalize(input.worldNormal);
                float ndotl = saturate(dot(n, -normalize(lightDir.xyz)));
                float3 baseColor = input.col * albedo.rgb * tex.Sample(samp, input.uv).rgb;

                float shadow = 1.0f;
                if (shadowParams.x > 0.5f) {
                    float4 lightClip = mul(float4(input.worldPos, 1.0f), lightViewProj);
                    float3 lightNdc = lightClip.xyz / lightClip.w;
                    float2 shadowUv = lightNdc.xy * float2(0.5f, -0.5f) + 0.5f;
                    if (shadowUv.x >= 0.0f && shadowUv.x <= 1.0f && shadowUv.y >= 0.0f && shadowUv.y <= 1.0f && lightNdc.z <= 1.0f) {
                        float stored = shadowMap.Sample(samp, shadowUv).r;
                        shadow = (lightNdc.z - shadowParams.y) <= stored ? 1.0f : 0.0f;
                    }
                }

                float3 lighting = ambientColor.rgb + lightColor.rgb * ndotl * shadow;
                return float4(baseColor * lighting, 1.0f);
            }";

        string shadowVsSource = @"
            cbuffer ShadowBuffer : register(b0) { row_major float4x4 lightViewProjWorld; };
            struct VS_INPUT { float3 pos : POSITION; };
            struct PS_INPUT { float4 pos : SV_POSITION; float depth : TEXCOORD0; };
            PS_INPUT main(VS_INPUT input) {
                PS_INPUT output;
                float4 p = mul(float4(input.pos, 1.0f), lightViewProjWorld);
                output.pos = p;
                output.depth = p.z / p.w;
                return output;
            }";

        string shadowPsSource = @"
            struct PS_INPUT { float4 pos : SV_POSITION; float depth : TEXCOORD0; };
            float4 main(PS_INPUT input) : SV_Target { return float4(input.depth, input.depth, input.depth, 1.0f); }";

        string skyboxVsSource = @"
            cbuffer FrameBuffer : register(b1) {
                float4 cameraPos;
                float4 lightDir;
                float4 lightColor;
                float4 ambientColor;
                float4 skyTop;
                float4 skyBottom;
                row_major float4x4 lightViewProj;
                float4 shadowParams;
                row_major float4x4 skyViewProj;
            };
            static const float3 SkyVerts[8] = {
                float3(-1,-1,-1), float3(1,-1,-1), float3(1,1,-1), float3(-1,1,-1),
                float3(-1,-1,1), float3(1,-1,1), float3(1,1,1), float3(-1,1,1)
            };
            static const int SkyIdx[36] = {
                0,1,2, 0,2,3, 1,5,6, 1,6,2, 5,4,7, 5,7,6,
                4,0,3, 4,3,7, 3,2,6, 3,6,7, 4,5,1, 4,1,0
            };
            struct VS_OUT { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            VS_OUT main(uint id : SV_VertexID) {
                float3 p = SkyVerts[SkyIdx[id]];
                VS_OUT output;
                output.pos = mul(float4(p, 1.0f), skyViewProj).xyww;
                output.dir = p;
                return output;
            }";

        string skyboxPsSource = @"
            TextureCube skyCube : register(t0);
            SamplerState samp : register(s0);
            struct VS_OUT { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            float4 main(VS_OUT input) : SV_Target { return skyCube.Sample(samp, normalize(input.dir)); }";

        string skyVsSource = @"
            struct VS_OUT { float4 pos : SV_POSITION; float t : TEXCOORD0; };
            VS_OUT main(uint id : SV_VertexID) {
                float2 uv = float2((id << 1) & 2, id & 2);
                VS_OUT output;
                output.pos = float4(uv * float2(2.0, -2.0) + float2(-1.0, 1.0), 1.0, 1.0);
                output.t = uv.y;
                return output;
            }";

        string skyPsSource = @"
            cbuffer FrameBuffer : register(b1) {
                float4 cameraPos;
                float4 lightDir;
                float4 lightColor;
                float4 ambientColor;
                float4 skyTop;
                float4 skyBottom;
            };
            struct VS_OUT { float4 pos : SV_POSITION; float t : TEXCOORD0; };
            float4 main(VS_OUT input) : SV_Target {
                return lerp(skyTop, skyBottom, saturate(input.t * 0.5));
            }";

        var vsBytes = Compiler.Compile(vsSource, "main", "mesh_vs", "vs_5_0");
        var psBytes = Compiler.Compile(psSource, "main", "mesh_ps", "ps_5_0");
        var skyVsBytes = Compiler.Compile(skyVsSource, "main", "sky_vs", "vs_5_0");
        var skyPsBytes = Compiler.Compile(skyPsSource, "main", "sky_ps", "ps_5_0");
        var shadowVsBytes = Compiler.Compile(shadowVsSource, "main", "shadow_vs", "vs_5_0");
        var shadowPsBytes = Compiler.Compile(shadowPsSource, "main", "shadow_ps", "ps_5_0");
        var skyboxVsBytes = Compiler.Compile(skyboxVsSource, "main", "skybox_vs", "vs_5_0");
        var skyboxPsBytes = Compiler.Compile(skyboxPsSource, "main", "skybox_ps", "ps_5_0");

        _vs = _device.CreateVertexShader(vsBytes.Span);
        _ps = _device.CreatePixelShader(psBytes.Span);
        _skyVs = _device.CreateVertexShader(skyVsBytes.Span);
        _skyPs = _device.CreatePixelShader(skyPsBytes.Span);
        _shadowVs = _device.CreateVertexShader(shadowVsBytes.Span);
        _shadowPs = _device.CreatePixelShader(shadowPsBytes.Span);
        _skyboxVs = _device.CreateVertexShader(skyboxVsBytes.Span);
        _skyboxPs = _device.CreatePixelShader(skyboxPsBytes.Span);
        _shadowCb = _device.CreateBuffer(new BufferDescription(64, BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));

        // Раскладка соответствует Vertex (stride 44). Шейдер использует POSITION, NORMAL и COLOR.
        var elements = new[]
        {
            new InputElementDescription("POSITION", 0, Format.R32G32B32_Float, 0, 0),
            new InputElementDescription("NORMAL", 0, Format.R32G32B32_Float, 12, 0),
            new InputElementDescription("TEXCOORD", 0, Format.R32G32_Float, 24, 0),
            new InputElementDescription("COLOR", 0, Format.R32G32B32_Float, 32, 0)
        };
        _layout = _device.CreateInputLayout(elements, vsBytes.Span);

        _cb = _device.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<ObjectBuffer>(), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
        _frameCb = _device.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<FrameConstants>(), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));

        _depthState = _device.CreateDepthStencilState(new DepthStencilDescription
        {
            DepthEnable = true,
            DepthWriteMask = DepthWriteMask.All,
            DepthFunc = ComparisonFunction.Less
        });

        // Для линий (сетка/гизмо-линии): тест глубины есть, записи нет.
        _lineDepthState = _device.CreateDepthStencilState(new DepthStencilDescription
        {
            DepthEnable = true,
            DepthWriteMask = DepthWriteMask.Zero,
            DepthFunc = ComparisonFunction.LessEqual
        });

        _rasterizerState = _device.CreateRasterizerState(new RasterizerDescription
        {
            FillMode = FillMode.Solid,
            CullMode = CullMode.None,
            FrontCounterClockwise = false,
            DepthClipEnable = true
        });

        _wireframeRasterizerState = _device.CreateRasterizerState(new RasterizerDescription
        {
            FillMode = FillMode.Wireframe,
            CullMode = CullMode.None,
            FrontCounterClockwise = false,
            DepthClipEnable = true
        });

        _sampler = _device.CreateSamplerState(new SamplerDescription
        {
            Filter = Filter.MinMagMipLinear,
            AddressU = TextureAddressMode.Wrap,
            AddressV = TextureAddressMode.Wrap,
            AddressW = TextureAddressMode.Wrap,
            ComparisonFunc = ComparisonFunction.Never,
            MinLOD = 0f,
            MaxLOD = float.MaxValue
        });

        _defaultTexture = new D3D11Texture(_device, TextureFactory.Solid(1, Vector4.One));

        _skyDepthState = _device.CreateDepthStencilState(new DepthStencilDescription
        {
            DepthEnable = false,
            DepthWriteMask = DepthWriteMask.Zero,
            DepthFunc = ComparisonFunction.Always
        });
    }

    public void DrawSky(IRenderTarget target)
    {
        if (target is not D3D11RenderTarget)
            return;

        _context.OMSetDepthStencilState(_skyDepthState);
        _context.RSSetState(_rasterizerState);
        _context.IASetInputLayout(null);
        _context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        _context.VSSetShader(_skyVs);
        _context.PSSetShader(_skyPs);
        _context.PSSetConstantBuffer(1, _frameCb);
        _context.Draw(3, 0);
    }

    private void EnsureShadowResources()
    {
        if (_shadowMap != null)
            return;

        var mapDesc = new Texture2DDescription
        {
            Width = ShadowSize,
            Height = ShadowSize,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.R32_Float,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.RenderTarget | BindFlags.ShaderResource,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };
        _shadowMap = _device.CreateTexture2D(mapDesc);
        _shadowRtv = _device.CreateRenderTargetView(_shadowMap);
        _shadowSrv = _device.CreateShaderResourceView(_shadowMap);

        var depthDesc = new Texture2DDescription
        {
            Width = ShadowSize,
            Height = ShadowSize,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.D32_Float,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.DepthStencil,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };
        _shadowDepth = _device.CreateTexture2D(depthDesc);
        _shadowDsv = _device.CreateDepthStencilView(_shadowDepth);
    }

    public void BeginShadowPass(Matrix4x4 lightViewProjection)
    {
        EnsureShadowResources();
        _shadowLightViewProj = lightViewProjection;

        _context.OMSetRenderTargets(_shadowRtv!, _shadowDsv!);
        _context.RSSetViewport(0, 0, ShadowSize, ShadowSize);
        _context.ClearRenderTargetView(_shadowRtv!, new Color4(1f, 1f, 1f, 1f));
        _context.ClearDepthStencilView(_shadowDsv!, DepthStencilClearFlags.Depth, 1f, 0);
        _context.RSSetState(_rasterizerState);
        _context.IASetInputLayout(_layout);
        _context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        _context.VSSetShader(_shadowVs);
        _context.PSSetShader(_shadowPs);
        _context.OMSetDepthStencilState(_depthState);
    }

    public void DrawShadow(IMesh mesh, Matrix4x4 world)
    {
        if (mesh is not D3D11Mesh d3dMesh)
            return;

        var matrix = world * _shadowLightViewProj;
        var mapped = _context.Map(_shadowCb, MapMode.WriteDiscard);
        Marshal.StructureToPtr(matrix, mapped.DataPointer, false);
        _context.Unmap(_shadowCb);

        _context.VSSetConstantBuffer(0, _shadowCb);
        _context.IASetVertexBuffer(0, d3dMesh.VertexBuffer, (uint)Marshal.SizeOf<Vertex>(), 0);
        _context.IASetIndexBuffer(d3dMesh.IndexBuffer, Format.R32_UInt, 0);
        _context.DrawIndexed((uint)d3dMesh.IndexCount, 0, 0);
    }

    public void EndShadowPass()
    {
    }

    public ICubemap CreateCubemap(SkyboxData data) => new D3D11CubeMap(_device, data);

    public void DrawSkybox(IRenderTarget target, ICubemap cubemap)
    {
        if (target is not D3D11RenderTarget || cubemap is not D3D11CubeMap cube)
            return;

        _context.OMSetDepthStencilState(_skyDepthState);
        _context.RSSetState(_rasterizerState);
        _context.IASetInputLayout(null);
        _context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        _context.VSSetShader(_skyboxVs);
        _context.PSSetShader(_skyboxPs);
        _context.VSSetConstantBuffer(1, _frameCb);
        _context.PSSetShaderResource(0, cube.Srv);
        _context.PSSetSampler(0, _sampler);
        _context.Draw(36, 0);
    }

    public ITexture CreateTexture(TextureData textureData) => new D3D11Texture(_device, textureData);

    public IMesh CreateMesh(MeshData meshData, MeshTopology topology = MeshTopology.TriangleList)
        => new D3D11Mesh(_device, meshData, topology);

    public void SetFrameConstants(FrameConstants frame)
    {
        var mapped = _context.Map(_frameCb, MapMode.WriteDiscard);
        Marshal.StructureToPtr(frame, mapped.DataPointer, false);
        _context.Unmap(_frameCb);
    }

    public void Draw(IRenderTarget target, IMesh mesh, Matrix4x4 world, Matrix4x4 viewProjection, Material material)
    {
        if (target is not D3D11RenderTarget)
            return;
        if (mesh is not D3D11Mesh d3dMesh)
            return;

        var cbData = new ObjectBuffer
        {
            World = world,
            ViewProjection = viewProjection,
            Albedo = material.Albedo
        };

        var mapped = _context.Map(_cb, MapMode.WriteDiscard);
        Marshal.StructureToPtr(cbData, mapped.DataPointer, false);
        _context.Unmap(_cb);

        bool isLines = d3dMesh.Topology == MeshTopology.LineList;

        _context.RSSetState(Wireframe && !isLines ? _wireframeRasterizerState : _rasterizerState);

        _context.IASetInputLayout(_layout);
        _context.IASetPrimitiveTopology(isLines ? PrimitiveTopology.LineList : PrimitiveTopology.TriangleList);
        _context.IASetVertexBuffer(0, d3dMesh.VertexBuffer, (uint)Marshal.SizeOf<Vertex>(), 0);
        _context.IASetIndexBuffer(d3dMesh.IndexBuffer, Format.R32_UInt, 0);

        _context.VSSetShader(_vs);
        _context.VSSetConstantBuffer(0, _cb);
        _context.PSSetShader(_ps);
        _context.PSSetConstantBuffer(0, _cb);
        _context.PSSetConstantBuffer(1, _frameCb);

        var srv = (material.Texture as D3D11Texture)?.Srv ?? _defaultTexture.Srv;
        _context.PSSetShaderResource(0, srv);
        _context.PSSetSampler(0, _sampler);
        _context.PSSetShaderResource(1, _shadowSrv!);
        _context.OMSetDepthStencilState(isLines ? _lineDepthState : _depthState);

        _context.DrawIndexed((uint)d3dMesh.IndexCount, 0, 0);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _vs?.Dispose();
        _ps?.Dispose();
        _layout?.Dispose();
        _cb?.Dispose();
        _frameCb?.Dispose();
        _depthState?.Dispose();
        _lineDepthState?.Dispose();
        _rasterizerState?.Dispose();
        _wireframeRasterizerState?.Dispose();
        _sampler?.Dispose();
        _defaultTexture?.Dispose();
        _skyDepthState?.Dispose();
        _skyVs?.Dispose();
        _skyPs?.Dispose();
        _shadowVs?.Dispose();
        _shadowPs?.Dispose();
        _shadowCb?.Dispose();
        _shadowSrv?.Dispose();
        _shadowRtv?.Dispose();
        _shadowMap?.Dispose();
        _shadowDsv?.Dispose();
        _shadowDepth?.Dispose();
        _skyboxVs?.Dispose();
        _skyboxPs?.Dispose();
    }
}
