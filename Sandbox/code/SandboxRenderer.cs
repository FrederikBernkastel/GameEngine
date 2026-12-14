using System.Numerics;

namespace Sandbox;

public sealed class SandboxRenderer : IDisposable
{
    private readonly IRenderer _renderer;
    private IRenderTarget _target;
    private readonly SceneRenderer _sceneRenderer;
    private readonly EditorUI _editor;

    public SandboxRenderer(IRenderer renderer, IRenderTarget target, SceneRenderer sceneRenderer, EditorUI editor)
    {
        _renderer = renderer;
        _target = target;
        _sceneRenderer = sceneRenderer;
        _editor = editor;
    }

    /// <summary>Пересоздаёт рендер-таргет вьюпорта с новым числом MSAA-сэмплов (рантайм).</summary>
    public void SetMSAA(int samples)
    {
        var old = _target;
        var target = _renderer.CreateRenderTarget(old.Width, old.Height, samples);
        _target = target;
        _editor.ViewportPanel.RenderTarget = target;
        old.Dispose();
    }

    public void Resize(Vector2 requestedSize)
    {
        if (requestedSize.X > 1 && requestedSize.Y > 1 &&
           ((int)requestedSize.X != _target.Width || (int)requestedSize.Y != _target.Height))
        {
            _target.Resize((int)requestedSize.X, (int)requestedSize.Y);
        }
    }

    public void Render(float time)
    {
        var context = _editor.Context;
        _renderer.ClearColor = SettingsManager.Current.BackgroundColorVector;

        var settings = SettingsManager.Current;
        _sceneRenderer.SkyEnabled = settings.SkyEnabled;
        _sceneRenderer.SkyboxEnabled = settings.SkyboxEnabled;
        _sceneRenderer.SkyboxId = settings.SkyboxId;
        _sceneRenderer.SkyTopColor = ToColor(settings.SkyTopColor, _sceneRenderer.SkyTopColor);
        _sceneRenderer.SkyBottomColor = ToColor(settings.SkyBottomColor, _sceneRenderer.SkyBottomColor);
        _sceneRenderer.ShadowsEnabled = settings.ShadowsEnabled;

        if (_sceneRenderer.ShadowsEnabled)
            _sceneRenderer.RenderShadowMap(context.Scene);

        float aspect = _target.Height > 0 ? (float)_target.Width / _target.Height : 1f;
        var (view, projection, cameraPosition) = context.GetCameraMatrices(aspect);

        _renderer.SetRenderTarget(_target);
        _renderer.BeginFrame();

        _sceneRenderer.Render(_target, context.Scene, view, projection, cameraPosition, context.Selected,
            drawGrid: context.ViewMode == ViewMode.Scene, wireframe: context.Wireframe);

        context.DrawCalls = _sceneRenderer.LastDrawCalls;
        context.Triangles = _sceneRenderer.LastTriangles;

        _renderer.EndFrame(false);
    }

    public void Dispose()
    {
        _sceneRenderer.Dispose();
    }

    private static Vector4 ToColor(float[] values, Vector4 fallback)
        => values is { Length: 4 } ? new Vector4(values[0], values[1], values[2], values[3]) : fallback;
}
