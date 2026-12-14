namespace Engine.Platform.Sdl;

public sealed unsafe class SdlWindow : IDisposable
{
    public SDLWindowPtr Handle { get; private set; }
    public nint Hwnd { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    public void Create(string title, int width, int height)
    {
        var titleBytes = System.Text.Encoding.UTF8.GetBytes(title);
        fixed (byte* titlePtr = titleBytes)
        {
            // SDL_WINDOW_BORDERLESS убирает рамку Windows
            Handle = SDL.CreateWindow(titlePtr, width, height, (ulong)(SDLWindowFlags.Resizable | SDLWindowFlags.Borderless));
        }

        if (Handle.IsNull)
            throw new Exception($"SDL_CreateWindow failed: {GetSdlError()}");

        if (!SDL.StartTextInput(Handle))
            throw new Exception($"SDL_StartTextInput failed: {GetSdlError()}");

        var props = SDL.GetWindowProperties(Handle);
        var hwndPtr = SDL.GetPointerProperty(props, SDL.SDL_PROP_WINDOW_WIN32_HWND_POINTER, null);

        if (hwndPtr == null)
            throw new PlatformNotSupportedException("Не удалось получить HWND из SDL3-окна.");

        Hwnd = (nint)hwndPtr;
        Width = width;
        Height = height;
    }

    public void Resize(int width, int height)
    {
        Width = width;
        Height = height;
    }

    public void Dispose()
    {
        if (!Handle.IsNull)
        {
            SDL.StopTextInput(Handle);
            SDL.DestroyWindow(Handle);
            Handle = default;
        }
    }

    public static string GetSdlError() =>
        Marshal.PtrToStringUTF8((nint)SDL.GetError()) ?? "unknown";
}
