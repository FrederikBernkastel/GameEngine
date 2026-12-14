namespace Engine.Rendering.D3D11;

/// <summary>Кубическая карта (TextureCube, immutable R8G8B8A8).</summary>
internal sealed class D3D11CubeMap : ICubemap
{
    private readonly ID3D11Texture2D _texture;
    private readonly ID3D11ShaderResourceView _srv;
    private bool _disposed;

    internal ID3D11ShaderResourceView Srv => _srv;

    internal D3D11CubeMap(ID3D11Device device, SkyboxData data)
    {
        var desc = new Texture2DDescription
        {
            Width = (uint)data.FaceSize,
            Height = (uint)data.FaceSize,
            MipLevels = 1,
            ArraySize = 6,
            Format = Format.R8G8B8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Immutable,
            BindFlags = BindFlags.ShaderResource,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.TextureCube
        };

        uint pitch = (uint)(data.FaceSize * 4);
        unsafe
        {
            fixed (byte* p0 = data.Faces[0].Pixels)
            fixed (byte* p1 = data.Faces[1].Pixels)
            fixed (byte* p2 = data.Faces[2].Pixels)
            fixed (byte* p3 = data.Faces[3].Pixels)
            fixed (byte* p4 = data.Faces[4].Pixels)
            fixed (byte* p5 = data.Faces[5].Pixels)
            {
                var subresources = new[]
                {
                    new SubresourceData((nint)p0, pitch),
                    new SubresourceData((nint)p1, pitch),
                    new SubresourceData((nint)p2, pitch),
                    new SubresourceData((nint)p3, pitch),
                    new SubresourceData((nint)p4, pitch),
                    new SubresourceData((nint)p5, pitch)
                };
                _texture = device.CreateTexture2D(desc, subresources);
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
