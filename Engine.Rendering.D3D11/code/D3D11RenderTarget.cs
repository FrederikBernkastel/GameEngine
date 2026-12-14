namespace Engine.Rendering.D3D11;

public sealed class D3D11RenderTarget : IRenderTarget
{
    private readonly ID3D11Device _device;
    private readonly int _sampleCount;

    private ID3D11Texture2D _texture = null!;
    private ID3D11RenderTargetView _rtv = null!;
    private ID3D11Texture2D? _resolveTexture;
    private ID3D11ShaderResourceView _srv = null!;
    private ID3D11Texture2D _depthTexture = null!;
    private ID3D11DepthStencilView _depthView = null!;
    private bool _disposed;

    public nint NativeShaderResourceView => _srv.NativePointer;
    public int Width { get; private set; }
    public int Height { get; private set; }

    public ID3D11RenderTargetView Rtv => _rtv;
    public ID3D11DepthStencilView Dsv => _depthView;

    public bool IsMultisampled => _sampleCount > 1;

    public D3D11RenderTarget(ID3D11Device device, int width, int height, int sampleCount = 1)
    {
        _device = device;
        _sampleCount = ClampSupported(device, sampleCount);
        Width = width;
        Height = height;
        CreateResources();
    }

    private static int ClampSupported(ID3D11Device device, int samples)
    {
        samples = samples <= 1 ? 1 : samples <= 2 ? 2 : samples <= 4 ? 4 : 8;
        if (samples > 1 && device.CheckMultisampleQualityLevels(Format.R8G8B8A8_UNorm, (uint)samples) == 0)
            return 1;
        return samples;
    }

    private void CreateResources()
    {
        var colorDesc = new Texture2DDescription
        {
            Width = (uint)Width,
            Height = (uint)Height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.R8G8B8A8_UNorm,
            SampleDescription = new SampleDescription((uint)_sampleCount, 0),
            Usage = ResourceUsage.Default,
            BindFlags = IsMultisampled ? BindFlags.RenderTarget : BindFlags.RenderTarget | BindFlags.ShaderResource,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };

        _texture = _device.CreateTexture2D(colorDesc);
        _rtv = _device.CreateRenderTargetView(_texture);

        if (IsMultisampled)
        {
            var resolveDesc = colorDesc;
            resolveDesc.SampleDescription = new SampleDescription(1, 0);
            resolveDesc.BindFlags = BindFlags.ShaderResource;
            _resolveTexture = _device.CreateTexture2D(resolveDesc);
            _srv = _device.CreateShaderResourceView(_resolveTexture);
        }
        else
        {
            _srv = _device.CreateShaderResourceView(_texture);
        }

        var depthDesc = new Texture2DDescription
        {
            Width = (uint)Width,
            Height = (uint)Height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.D32_Float,
            SampleDescription = new SampleDescription((uint)_sampleCount, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.DepthStencil,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };
        _depthTexture = _device.CreateTexture2D(depthDesc);
        _depthView = _device.CreateDepthStencilView(_depthTexture);
    }

    /// <summary>Разрешает MSAA-таргет в SRV-текстуру (no-op для non-MSAA).</summary>
    internal void Resolve(ID3D11DeviceContext context)
    {
        if (IsMultisampled && _resolveTexture != null)
            context.ResolveSubresource(_resolveTexture, 0, _texture, 0, Format.R8G8B8A8_UNorm);
    }

    public void Resize(int width, int height)
    {
        if (width <= 0 || height <= 0 || (width == Width && height == Height)) return;

        Width = width;
        Height = height;

        _srv.Dispose();
        _rtv.Dispose();
        _texture.Dispose();
        _depthView.Dispose();
        _depthTexture.Dispose();
        _resolveTexture?.Dispose();
        _resolveTexture = null;

        CreateResources();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _srv?.Dispose();
        _rtv?.Dispose();
        _texture?.Dispose();
        _depthView?.Dispose();
        _depthTexture?.Dispose();
        _resolveTexture?.Dispose();
    }
}
