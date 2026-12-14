using System.Numerics;

namespace Engine.Rendering.D3D11;

public sealed class D3D11Renderer : IRenderer
{
    private ID3D11Device _device = null!;
    private ID3D11DeviceContext _context = null!;
    private IDXGISwapChain1 _swapChain = null!;
    private ID3D11RenderTargetView _backBufferRtv = null!;
    private int _width, _height;
    private bool _disposed;

    private IRenderTarget? _currentTarget;

    public string Name => "Direct3D 11";
    public nint NativeDevice => _device.NativePointer;
    public nint NativeContext => _context.NativePointer;

    public ID3D11Device Device => _device;
    public ID3D11DeviceContext Context => _context;

    public Vector4 ClearColor { get; set; } = new(0.2f, 0.3f, 0.4f, 1f);

    public void Initialize(nint hwnd, int width, int height)
    {
        _width = width;
        _height = height;

        var creationFlags = DeviceCreationFlags.BgraSupport;
#if DEBUG
        creationFlags |= DeviceCreationFlags.Debug;
#endif

        VorticeD3D11.D3D11CreateDevice(
            adapter: null,
            DriverType.Hardware,
            creationFlags,
            [FeatureLevel.Level_11_1, FeatureLevel.Level_11_0],
            out _device, out _context).CheckError();

        using var dxgiDevice = _device.QueryInterface<IDXGIDevice>();
        using var adapter = dxgiDevice.GetAdapter();
        using var factory = adapter.GetParent<IDXGIFactory2>();

        var desc = new SwapChainDescription1
        {
            Width = (uint)width,
            Height = (uint)height,
            Format = Format.R8G8B8A8_UNorm,
            BufferCount = 2,
            BufferUsage = Usage.RenderTargetOutput,
            SampleDescription = new SampleDescription(1, 0),
            SwapEffect = SwapEffect.FlipDiscard,
            Scaling = Scaling.Stretch,
            AlphaMode = AlphaMode.Ignore
        };
        _swapChain = factory.CreateSwapChainForHwnd(_device, hwnd, desc);

        CreateBackBuffer();
    }

    private void CreateBackBuffer()
    {
        using var backBuffer = _swapChain.GetBuffer<ID3D11Texture2D>(0u);
        _backBufferRtv = _device.CreateRenderTargetView(backBuffer);
    }

    public IRenderTarget CreateRenderTarget(int width, int height, int sampleCount = 1)
    {
        return new D3D11RenderTarget(_device, width, height, sampleCount);
    }

    public void SetRenderTarget(IRenderTarget? target)
    {
        _currentTarget = target;
    }

    public void Resize(int width, int height)
    {
        if (width == 0 || height == 0) return;
        _width = width;
        _height = height;

        _context.UnsetRenderTargets();
        _backBufferRtv.Dispose();

        _swapChain.ResizeBuffers(2, (uint)width, (uint)height, Format.R8G8B8A8_UNorm);
        CreateBackBuffer();
    }

    public void BeginFrame()
    {
        if (_currentTarget is D3D11RenderTarget d3dTarget)
        {
            _context.OMSetRenderTargets(d3dTarget.Rtv, d3dTarget.Dsv);
            _context.RSSetViewport(0, 0, d3dTarget.Width, d3dTarget.Height);
            _context.ClearRenderTargetView(d3dTarget.Rtv, new Color4(ClearColor.X, ClearColor.Y, ClearColor.Z, ClearColor.W));
            _context.ClearDepthStencilView(d3dTarget.Dsv, DepthStencilClearFlags.Depth, 1.0f, 0);
        }
        else
        {
            _context.OMSetRenderTargets(_backBufferRtv);
            _context.RSSetViewport(0, 0, _width, _height);
            _context.ClearRenderTargetView(_backBufferRtv, new Color4(0.10f, 0.11f, 0.13f, 1f));
        }
    }

    public void EndFrame(bool vsync)
    {
        if (_currentTarget is D3D11RenderTarget target)
        {
            target.Resolve(_context);
            return;
        }

        _swapChain.Present(vsync ? 1u : 0u, PresentFlags.None);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _context?.ClearState();
        _context?.Flush();
        _backBufferRtv?.Dispose();
        _swapChain?.Dispose();
        _context?.Dispose();
        _device?.Dispose();
    }
}
