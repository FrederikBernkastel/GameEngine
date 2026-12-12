namespace Engine.Rendering.D3D11;

public sealed class D3D11RenderTarget : IRenderTarget
{
    private readonly ID3D11Device _device;
    private ID3D11Texture2D _texture = null!;
    private ID3D11RenderTargetView _rtv = null!;
    private ID3D11ShaderResourceView _srv = null!;
    private bool _disposed;

    public nint NativeShaderResourceView => _srv.NativePointer;
    public int Width { get; private set; }
    public int Height { get; private set; }

    public ID3D11RenderTargetView Rtv => _rtv;

    public D3D11RenderTarget(ID3D11Device device, int width, int height)
    {
        _device = device;
        Width = width;
        Height = height;
        CreateResources();
    }

    private void CreateResources()
    {
        var texDesc = new Texture2DDescription
        {
            Width = (uint)Width,
            Height = (uint)Height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.R8G8B8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.RenderTarget | BindFlags.ShaderResource,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };

        _texture = _device.CreateTexture2D(texDesc);
        _rtv = _device.CreateRenderTargetView(_texture);
        _srv = _device.CreateShaderResourceView(_texture);
    }

    public void Resize(int width, int height)
    {
        if (width <= 0 || height <= 0 || (width == Width && height == Height)) return;

        Width = width;
        Height = height;

        _srv.Dispose();
        _rtv.Dispose();
        _texture.Dispose();

        CreateResources();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _srv?.Dispose();
        _rtv?.Dispose();
        _texture?.Dispose();
    }
}
