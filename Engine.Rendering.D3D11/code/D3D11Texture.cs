namespace Engine.Rendering.D3D11;

/// <summary>GPU-текстура (immutable R8G8B8A8).</summary>
internal sealed class D3D11Texture : ITexture
{
    private readonly ID3D11Texture2D _texture;
    private readonly ID3D11ShaderResourceView _srv;
    private bool _disposed;

    public int Width { get; }
    public int Height { get; }

    internal ID3D11ShaderResourceView Srv => _srv;

    internal D3D11Texture(ID3D11Device device, TextureData data)
    {
        Width = data.Width;
        Height = data.Height;

        var desc = new Texture2DDescription
        {
            Width = (uint)data.Width,
            Height = (uint)data.Height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.R8G8B8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Immutable,
            BindFlags = BindFlags.ShaderResource,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None
        };

        unsafe
        {
            fixed (byte* pixels = data.Pixels)
            {
                var initial = new SubresourceData((nint)pixels, (uint)(data.Width * 4));
                _texture = device.CreateTexture2D(desc, new[] { initial });
            }
        }

        _srv = device.CreateShaderResourceView(_texture);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _srv?.Dispose();
        _texture?.Dispose();
    }
}
