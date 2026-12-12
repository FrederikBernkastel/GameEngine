using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Engine.Rendering.D3D11;

public sealed class D3D11CubeRenderer : IDisposable
{
    private ID3D11Device _device;
    private ID3D11DeviceContext _context;

    private ID3D11VertexShader _vs = null!;
    private ID3D11PixelShader _ps = null!;
    private ID3D11InputLayout _layout = null!;
    private ID3D11Buffer _vb = null!;
    private ID3D11Buffer _ib = null!;
    private ID3D11Buffer _cb = null!;
    private ID3D11DepthStencilState _depthState = null!;
    private ID3D11RasterizerState _rasterizerState = null!;

    private ID3D11Texture2D _depthTexture = null!;
    private ID3D11DepthStencilView _depthView = null!;

    [StructLayout(LayoutKind.Sequential)]
    private struct Vertex { public Vector3 Position; public Vector3 Color; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MatrixBuffer { public Matrix4x4 MVP; }

    public D3D11CubeRenderer(ID3D11Device device, ID3D11DeviceContext context)
    {
        _device = device;
        _context = context;
        Initialize();
    }

    private void Initialize()
    {
        // ИСПОЛЬЗУЕМ row_major и mul(vector, matrix)
        string vsSource = @"
            cbuffer MatrixBuffer : register(b0) { row_major float4x4 mvp; };
            struct VS_INPUT { float3 pos : POSITION; float3 col : COLOR; };
            struct PS_INPUT { float4 pos : SV_POSITION; float3 col : COLOR; };
            PS_INPUT main(VS_INPUT input) {
                PS_INPUT output;
                output.pos = mul(float4(input.pos, 1.0f), mvp);
                output.col = input.col;
                return output;
            }";

        string psSource = @"
            struct PS_INPUT { float4 pos : SV_POSITION; float3 col : COLOR; };
            float4 main(PS_INPUT input) : SV_Target { return float4(input.col, 1.0f); }";

        var vsBytes = Compiler.Compile(vsSource, "main", "cube_vs", "vs_5_0");
        var psBytes = Compiler.Compile(psSource, "main", "cube_ps", "ps_5_0");

        _vs = _device.CreateVertexShader(vsBytes.Span);
        _ps = _device.CreatePixelShader(psBytes.Span);

        var elements = new[] {
            new InputElementDescription("POSITION", 0, Format.R32G32B32_Float, 0, 0),
            new InputElementDescription("COLOR", 0, Format.R32G32B32_Float, 12, 0)
        };
        _layout = _device.CreateInputLayout(elements, vsBytes.Span);

        var vertices = new Vertex[]
        {
            new() { Position = new(-1, -1, -1), Color = new(1, 0, 0) }, new() { Position = new(-1,  1, -1), Color = new(1, 0, 0) },
            new() { Position = new( 1,  1, -1), Color = new(1, 0, 0) }, new() { Position = new( 1, -1, -1), Color = new(1, 0, 0) },
            new() { Position = new(-1, -1,  1), Color = new(0, 1, 0) }, new() { Position = new( 1, -1,  1), Color = new(0, 1, 0) },
            new() { Position = new( 1,  1,  1), Color = new(0, 1, 0) }, new() { Position = new(-1,  1,  1), Color = new(0, 1, 0) },
            new() { Position = new(-1,  1, -1), Color = new(0, 0, 1) }, new() { Position = new(-1,  1,  1), Color = new(0, 0, 1) },
            new() { Position = new( 1,  1,  1), Color = new(0, 0, 1) }, new() { Position = new( 1,  1, -1), Color = new(0, 0, 1) },
            new() { Position = new(-1, -1, -1), Color = new(1, 1, 0) }, new() { Position = new( 1, -1, -1), Color = new(1, 1, 0) },
            new() { Position = new( 1, -1,  1), Color = new(1, 1, 0) }, new() { Position = new(-1, -1,  1), Color = new(1, 1, 0) },
            new() { Position = new(-1, -1, -1), Color = new(1, 0, 1) }, new() { Position = new(-1, -1,  1), Color = new(1, 0, 1) },
            new() { Position = new(-1,  1,  1), Color = new(1, 0, 1) }, new() { Position = new(-1,  1, -1), Color = new(1, 0, 1) },
            new() { Position = new( 1, -1, -1), Color = new(0, 1, 1) }, new() { Position = new( 1,  1, -1), Color = new(0, 1, 1) },
            new() { Position = new( 1,  1,  1), Color = new(0, 1, 1) }, new() { Position = new( 1, -1,  1), Color = new(0, 1, 1) }
        };

        var indices = new ushort[]
        {
            0, 1, 2, 0, 2, 3,      4, 5, 6, 4, 6, 7,      8, 9, 10, 8, 10, 11,
            12, 13, 14, 12, 14, 15, 16, 17, 18, 16, 18, 19, 20, 21, 22, 20, 22, 23
        };

        unsafe
        {
            fixed (Vertex* vPtr = vertices)
                _vb = _device.CreateBuffer(new BufferDescription((uint)(vertices.Length * Marshal.SizeOf<Vertex>()), BindFlags.VertexBuffer, ResourceUsage.Immutable), (nint)vPtr);
            fixed (ushort* iPtr = indices)
                _ib = _device.CreateBuffer(new BufferDescription((uint)(indices.Length * sizeof(ushort)), BindFlags.IndexBuffer, ResourceUsage.Immutable), (nint)iPtr);
        }

        _cb = _device.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<MatrixBuffer>(), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));

        _depthState = _device.CreateDepthStencilState(new DepthStencilDescription
        {
            DepthEnable = true,
            DepthWriteMask = DepthWriteMask.All,
            DepthFunc = ComparisonFunction.Less
        });

        _rasterizerState = _device.CreateRasterizerState(new RasterizerDescription
        {
            FillMode = FillMode.Solid,
            CullMode = CullMode.None,
            FrontCounterClockwise = false,
            DepthClipEnable = true
        });
    }

    public void EnsureDepthBuffer(int width, int height)
    {
        if (_depthTexture != null && _depthTexture.Description.Width == width && _depthTexture.Description.Height == height)
            return;

        _depthView?.Dispose();
        _depthTexture?.Dispose();

        var depthDesc = new Texture2DDescription
        {
            Width = (uint)width,
            Height = (uint)height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.D32_Float,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.DepthStencil
        };
        _depthTexture = _device.CreateTexture2D(depthDesc);
        _depthView = _device.CreateDepthStencilView(_depthTexture);
    }

    public void Draw(ID3D11RenderTargetView targetRtv, Matrix4x4 mvp, int targetWidth, int targetHeight)
    {
        if (_vs == null) return;

        EnsureDepthBuffer(targetWidth, targetHeight);

        _context.OMSetRenderTargets(targetRtv, _depthView);
        _context.ClearDepthStencilView(_depthView, DepthStencilClearFlags.Depth, 1.0f, 0);
        _context.RSSetState(_rasterizerState);

        // ВАЖНО: НЕ транспонируем, так как матрица уже Row-Major
        var cbData = new MatrixBuffer { MVP = mvp };

        var mapped = _context.Map(_cb, MapMode.WriteDiscard);
        Marshal.StructureToPtr(cbData, mapped.DataPointer, false);
        _context.Unmap(_cb);

        _context.IASetInputLayout(_layout);
        _context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        _context.IASetVertexBuffer(0, _vb, (uint)Marshal.SizeOf<Vertex>(), 0);
        _context.IASetIndexBuffer(_ib, Format.R16_UInt, 0);

        _context.VSSetShader(_vs);
        _context.VSSetConstantBuffer(0, _cb);
        _context.PSSetShader(_ps);
        _context.OMSetDepthStencilState(_depthState);

        _context.DrawIndexed(36, 0, 0);
    }

    public void Dispose()
    {
        _vs?.Dispose(); _ps?.Dispose(); _layout?.Dispose();
        _vb?.Dispose(); _ib?.Dispose(); _cb?.Dispose();
        _depthState?.Dispose(); _rasterizerState?.Dispose();
        _depthView?.Dispose(); _depthTexture?.Dispose();
    }
}
