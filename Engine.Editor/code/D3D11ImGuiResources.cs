using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Mathematics;

namespace Engine.Editor;

internal sealed class D3D11ImGuiResources : IDisposable
{
    public ID3D11VertexShader VertexShader { get; private set; } = null!;
    public ID3D11PixelShader PixelShader { get; private set; } = null!;
    public ID3D11InputLayout InputLayout { get; private set; } = null!;
    public ID3D11Buffer ConstantBuffer { get; private set; } = null!;
    public ID3D11BlendState BlendState { get; private set; } = null!;
    public ID3D11RasterizerState RasterizerState { get; private set; } = null!;
    public ID3D11DepthStencilState DepthStencilState { get; private set; } = null!;
    public ID3D11SamplerState SamplerState { get; private set; } = null!;
    public ID3D11ShaderResourceView FontTextureView { get; private set; } = null!;

    public unsafe void Create(ID3D11Device device)
    {
        var vsBytes = Compiler.Compile(ImGuiShaderSource.Vertex, "main", "imgui_vs", "vs_5_0");
        var psBytes = Compiler.Compile(ImGuiShaderSource.Pixel, "main", "imgui_ps", "ps_5_0");

        VertexShader = device.CreateVertexShader(vsBytes.Span);
        PixelShader = device.CreatePixelShader(psBytes.Span);

        var inputElements = new[]
        {
            new InputElementDescription("POSITION", 0, Format.R32G32_Float, 0, 0),
            new InputElementDescription("TEXCOORD", 0, Format.R32G32_Float, 8, 0),
            new InputElementDescription("COLOR", 0, Format.R8G8B8A8_UNorm, 16, 0)
        };
        InputLayout = device.CreateInputLayout(inputElements, vsBytes.Span);

        ConstantBuffer = device.CreateBuffer(new BufferDescription(64, BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));

        var blendDesc = new BlendDescription { AlphaToCoverageEnable = false, IndependentBlendEnable = false };
        blendDesc.RenderTarget[0] = new RenderTargetBlendDescription
        {
            BlendEnable = true,
            SourceBlend = Blend.SourceAlpha,
            DestinationBlend = Blend.InverseSourceAlpha,
            BlendOperation = BlendOperation.Add,
            SourceBlendAlpha = Blend.One,
            DestinationBlendAlpha = Blend.InverseSourceAlpha,
            BlendOperationAlpha = BlendOperation.Add,
            RenderTargetWriteMask = ColorWriteEnable.All
        };
        BlendState = device.CreateBlendState(blendDesc);

        RasterizerState = device.CreateRasterizerState(new RasterizerDescription
        {
            FillMode = FillMode.Solid,
            CullMode = CullMode.None,
            ScissorEnable = true,
            DepthClipEnable = true
        });

        DepthStencilState = device.CreateDepthStencilState(new DepthStencilDescription
        {
            DepthEnable = false,
            DepthWriteMask = DepthWriteMask.Zero,
            DepthFunc = ComparisonFunction.Always,
            StencilEnable = false
        });

        SamplerState = device.CreateSamplerState(new SamplerDescription
        {
            Filter = Filter.MinMagMipLinear,
            AddressU = TextureAddressMode.Clamp,
            AddressV = TextureAddressMode.Clamp,
            AddressW = TextureAddressMode.Clamp,
            MipLODBias = 0.0f,
            MaxAnisotropy = 1,
            ComparisonFunc = ComparisonFunction.Always,
            BorderColor = new Color4(0, 0, 0, 0),
            MinLOD = 0.0f,
            MaxLOD = 0.0f
        });
    }

    public unsafe void CreateFontTexture(ID3D11Device device)
    {
        var io = ImGui.GetIO();
        io.Fonts.GetTexDataAsRGBA32(out byte* pixels, out int width, out int height);

        var texDesc = new Texture2DDescription
        {
            Width = (uint)width,
            Height = (uint)height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.R8G8B8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.ShaderResource,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };

        var subresourceData = new SubresourceData((nint)pixels, (uint)(width * 4));
        using var texture = device.CreateTexture2D(texDesc, new[] { subresourceData });
        FontTextureView = device.CreateShaderResourceView(texture);

        io.Fonts.SetTexID((nint)FontTextureView.NativePointer);
        io.Fonts.ClearTexData();
    }

    public void Dispose()
    {
        VertexShader?.Dispose();
        PixelShader?.Dispose();
        InputLayout?.Dispose();
        ConstantBuffer?.Dispose();
        BlendState?.Dispose();
        RasterizerState?.Dispose();
        DepthStencilState?.Dispose();
        SamplerState?.Dispose();
        FontTextureView?.Dispose();
    }
}
