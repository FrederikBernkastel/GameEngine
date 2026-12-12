using System.Runtime.InteropServices;
using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Mathematics;

namespace Engine.Editor;

public sealed class D3D11ImGuiLayer : IImGuiLayer
{
    private ID3D11Device _device = null!;
    private ID3D11DeviceContext _context = null!;
    private D3D11ImGuiResources _resources = null!;
    private bool _initialized;

    private ID3D11Buffer _vertexBuffer = null!;
    private ID3D11Buffer _indexBuffer = null!;
    private int _vertexBufferSize = 5000;
    private int _indexBufferSize = 10000;

    private ImFontPtr _font16 = default;
    private ImFontPtr _font20 = default;
    private ImFontPtr _fontIcons = default;
    private nint _iniFilenamePtr = 0;

    public unsafe void Initialize(nint hwnd, nint d3dDevice, nint d3dContext)
    {
        Marshal.AddRef(d3dDevice);
        Marshal.AddRef(d3dContext);

        _device = new ID3D11Device(d3dDevice);
        _context = new ID3D11DeviceContext(d3dContext);

        ImGui.CreateContext();
        ImGui.StyleColorsDark();

        var io = ImGui.GetIO();
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;

        // 1. Основной шрифт 16px
        _font16 = io.Fonts.AddFontFromFileTTF("C:\\Windows\\Fonts\\segoeui.ttf", 16f, null, io.Fonts.GetGlyphRangesCyrillic());

        // 2. Иконки вшиваются прямо в 16-й шрифт
        string iconFontPath = SettingsManager.Current.IconFontPath;
        if (!string.IsNullOrEmpty(iconFontPath) && File.Exists(iconFontPath))
        {
            try
            {
                ushort[] ranges = { 0xf000, 0xf999, 0 };
                fixed (ushort* rangesPtr = ranges)
                {
                    var config = ImGuiNative.ImFontConfig_ImFontConfig();
                    config->MergeMode = 1;
                    config->PixelSnapH = 1;
                    config->GlyphMinAdvanceX = 16f;

                    io.Fonts.AddFontFromFileTTF(iconFontPath, 16f, config, (IntPtr)rangesPtr);
                    ImGuiNative.ImFontConfig_destroy(config);
                }
                Logger.Info($"Icon font merged into default successfully from: {iconFontPath}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to load icon font: {ex.Message}");
            }
        }

        // 3. Увеличенный шрифт 20px
        _font20 = io.Fonts.AddFontFromFileTTF("C:\\Windows\\Fonts\\segoeui.ttf", 20f, null, io.Fonts.GetGlyphRangesCyrillic());

        _resources = new D3D11ImGuiResources();
        _resources.Create(_device);

        _vertexBuffer = _device.CreateBuffer(new BufferDescription((uint)(_vertexBufferSize * 20), BindFlags.VertexBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
        _indexBuffer = _device.CreateBuffer(new BufferDescription((uint)(_indexBufferSize * 2), BindFlags.IndexBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));

        _initialized = true;
    }

    public void NewFrame(float deltaTime)
    {
        if (_resources.FontTextureView == null) _resources.CreateFontTexture(_device);
        ImGui.GetIO().DeltaTime = deltaTime;
        ImGui.NewFrame();
    }

    public unsafe void Render()
    {
        ImGui.Render();
        var drawData = ImGui.GetDrawData();
        if (drawData.CmdListsCount == 0) return;

        _context.RSSetViewport(0, 0, drawData.DisplaySize.X, drawData.DisplaySize.Y);
        UpdateProjectionMatrix(drawData);
        BindPipelineState();
        RenderCommandLists(drawData);
    }

    private unsafe void UpdateProjectionMatrix(ImDrawDataPtr drawData)
    {
        var L = drawData.DisplayPos.X;
        var R = drawData.DisplayPos.X + drawData.DisplaySize.X;
        var T = drawData.DisplayPos.Y;
        var B = drawData.DisplayPos.Y + drawData.DisplaySize.Y;

        var mvp = new float[]
        {
            2.0f / (R - L), 0.0f, 0.0f, 0.0f,
            0.0f, 2.0f / (T - B), 0.0f, 0.0f,
            0.0f, 0.0f, 0.5f, 0.0f,
            (R + L) / (L - R), (T + B) / (B - T), 0.5f, 1.0f
        };

        var mapped = _context.Map(_resources.ConstantBuffer, MapMode.WriteDiscard);
        fixed (float* p = mvp) Buffer.MemoryCopy(p, (void*)mapped.DataPointer, 64, 64);
        _context.Unmap(_resources.ConstantBuffer);
    }

    private void BindPipelineState()
    {
        _context.IASetInputLayout(_resources.InputLayout);
        _context.IASetPrimitiveTopology(Vortice.Direct3D.PrimitiveTopology.TriangleList);
        _context.VSSetShader(_resources.VertexShader);
        _context.VSSetConstantBuffer(0, _resources.ConstantBuffer);
        _context.PSSetShader(_resources.PixelShader);
        _context.PSSetShaderResource(0, _resources.FontTextureView);
        _context.PSSetSampler(0, _resources.SamplerState);
        _context.OMSetBlendState(_resources.BlendState);
        _context.OMSetDepthStencilState(_resources.DepthStencilState);
        _context.RSSetState(_resources.RasterizerState);
    }

    private unsafe void RenderCommandLists(ImDrawDataPtr drawData)
    {
        for (int n = 0; n < drawData.CmdListsCount; n++)
        {
            var cmdList = drawData.CmdLists[n];

            var vtxSize = cmdList.VtxBuffer.Size * 20;
            if (vtxSize > _vertexBufferSize * 20)
            {
                _vertexBufferSize = cmdList.VtxBuffer.Size + 5000;
                _vertexBuffer.Dispose();
                _vertexBuffer = _device.CreateBuffer(new BufferDescription((uint)(_vertexBufferSize * 20), BindFlags.VertexBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
            }

            var vtxMapped = _context.Map(_vertexBuffer, MapMode.WriteDiscard);
            Buffer.MemoryCopy((void*)cmdList.VtxBuffer.Data, (void*)vtxMapped.DataPointer, vtxSize, vtxSize);
            _context.Unmap(_vertexBuffer);

            var idxSize = cmdList.IdxBuffer.Size * 2;
            if (idxSize > _indexBufferSize * 2)
            {
                _indexBufferSize = cmdList.IdxBuffer.Size + 10000;
                _indexBuffer.Dispose();
                _indexBuffer = _device.CreateBuffer(new BufferDescription((uint)(_indexBufferSize * 2), BindFlags.IndexBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
            }

            var idxMapped = _context.Map(_indexBuffer, MapMode.WriteDiscard);
            Buffer.MemoryCopy((void*)cmdList.IdxBuffer.Data, (void*)idxMapped.DataPointer, idxSize, idxSize);
            _context.Unmap(_indexBuffer);

            _context.IASetVertexBuffer(0, _vertexBuffer, 20, 0);
            _context.IASetIndexBuffer(_indexBuffer, Format.R16_UInt, 0);

            nint lastTextureId = 0;

            for (int i = 0; i < cmdList.CmdBuffer.Size; i++)
            {
                var cmd = cmdList.CmdBuffer[i];
                var rect = cmd.ClipRect;

                _context.RSSetScissorRect(
                    Math.Max(0, (int)rect.X),
                    Math.Max(0, (int)rect.Y),
                    Math.Max(0, (int)rect.Z),
                    Math.Max(0, (int)rect.W)
                );

                if (cmd.TextureId != lastTextureId)
                {
                    lastTextureId = cmd.TextureId;

                    if (lastTextureId == 0)
                        _context.PSSetShaderResource(0, (ID3D11ShaderResourceView?)null);
                    else
                        _context.PSSetShaderResource(0, new ID3D11ShaderResourceView(lastTextureId));
                }

                _context.DrawIndexed((uint)cmd.ElemCount, (uint)cmd.IdxOffset, (int)cmd.VtxOffset);
            }
        }
    }

    public void Resize(int width, int height) => ImGui.GetIO().DisplaySize = new System.Numerics.Vector2(width, height);
    public void ShowDemoWindow() => ImGui.ShowDemoWindow();
    public void PushLargeFont() => ImGui.PushFont(_font20);
    public void PushIconFont() => ImGui.PushFont(_fontIcons);
    public void PopFont() => ImGui.PopFont();

    public void ApplyTheme(bool isDark)
    {
        if (isDark) ImGui.StyleColorsDark();
        else ImGui.StyleColorsLight();
    }

    public void ApplyStyle(float windowRounding, float frameRounding)
    {
        var style = ImGui.GetStyle();
        style.WindowRounding = windowRounding;
        style.FrameRounding = frameRounding;
    }

    public void ApplyCustomColors(Dictionary<string, System.Numerics.Vector4> colors)
    {
        var style = ImGui.GetStyle();
        foreach (var kvp in colors)
            if (Enum.TryParse<ImGuiCol>(kvp.Key, out var col))
                style.Colors[(int)col] = kvp.Value;
    }

    public unsafe void SetLayoutSaving(bool enable)
    {
        var io = ImGui.GetIO();
        if (enable)
        {
            if (_iniFilenamePtr == 0)
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes("imgui.ini\0");
                _iniFilenamePtr = Marshal.AllocHGlobal(bytes.Length);
                Marshal.Copy(bytes, 0, _iniFilenamePtr, bytes.Length);
            }
            io.NativePtr->IniFilename = (byte*)_iniFilenamePtr;
        }
        else io.NativePtr->IniFilename = null;
    }

    public void Dispose()
    {
        if (!_initialized) return;
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
        _resources?.Dispose();
        _device?.Dispose();
        _context?.Dispose();
        if (_iniFilenamePtr != 0) Marshal.FreeHGlobal(_iniFilenamePtr);
        ImGui.DestroyContext();
        _initialized = false;
    }
}
