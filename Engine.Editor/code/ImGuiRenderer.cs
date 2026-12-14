using Vortice.Mathematics;

namespace Engine.Editor;

internal sealed class ImGuiRenderer : IDisposable
{
    private readonly ID3D11Device _device;
    private readonly ID3D11DeviceContext _context;
    private readonly D3D11ImGuiResources _resources;
    private readonly ImFontPtr _font20;

    private ID3D11Buffer _vertexBuffer = null!;
    private ID3D11Buffer _indexBuffer = null!;
    private int _vertexBufferSize = 5000;
    private int _indexBufferSize = 10000;

    public ImGuiRenderer(ID3D11Device device, ID3D11DeviceContext context, D3D11ImGuiResources resources, ImFontPtr font20)
    {
        _device = device;
        _context = context;
        _resources = resources;
        _font20 = font20;

        _vertexBuffer = _device.CreateBuffer(new BufferDescription((uint)(_vertexBufferSize * 20), BindFlags.VertexBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
        _indexBuffer = _device.CreateBuffer(new BufferDescription((uint)(_indexBufferSize * 2), BindFlags.IndexBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
    }

    public void NewFrame(float deltaTime)
    {
        if (_resources.FontTextureView == null)
        {
            _resources.CreateFontTexture(_device);
        }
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

    public void PushLargeFont() => ImGui.PushFont(_font20);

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

                _context.RSSetScissorRect(Math.Max(0, (int)rect.X), Math.Max(0, (int)rect.Y), Math.Max(0, (int)rect.Z), Math.Max(0, (int)rect.W));

                if (cmd.TextureId != lastTextureId)
                {
                    lastTextureId = cmd.TextureId;

                    if (lastTextureId == 0)
                        _context.PSSetShaderResource(0, null!); // ИСПРАВЛЕНО: используем null!
                    else
                        _context.PSSetShaderResource(0, new ID3D11ShaderResourceView(lastTextureId));
                }

                _context.DrawIndexed((uint)cmd.ElemCount, (uint)cmd.IdxOffset, (int)cmd.VtxOffset);
            }
        }
    }

    public void Dispose()
    {
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
    }
}
