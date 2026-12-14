using System.IO;

namespace Engine.Rendering;

/// <summary>
/// Загрузка кубической карты из 6 изображений. Порядок граней: +X,-X,+Y,-Y,+Z,-Z.
/// Ищет файлы по именам: px/nx/py/ny/pz/nz (также posx/negx/right/left/up/down/front/back).
/// </summary>
public static class SkyboxLoader
{
    private static readonly string[][] FaceSuffixes =
    {
        new[] { "px", "posx", "right" },
        new[] { "nx", "negx", "left" },
        new[] { "py", "posy", "up" },
        new[] { "ny", "negy", "down" },
        new[] { "pz", "posz", "front" },
        new[] { "nz", "negz", "back" }
    };

    /// <summary>Загружает 6 граней по явным путям (порядок: +X,-X,+Y,-Y,+Z,-Z).</summary>
    public static SkyboxData? LoadFaces(string[] paths)
    {
        if (paths == null || paths.Length != 6)
            return null;

        var faces = new TextureData[6];
        for (int i = 0; i < 6; i++)
        {
            var face = ImageLoader.Load(paths[i]);
            if (face == null)
                return null;
            faces[i] = face;
        }

        int size = faces[0].Width;
        if (faces.Any(f => f.Width != size || f.Height != size))
            return null;

        return new SkyboxData(size, faces);
    }

    /// <summary>Загружает кубическую карту из папки, находя грани по именам файлов.</summary>
    public static SkyboxData? LoadFromDirectory(string directory)
    {
        if (!Directory.Exists(directory))
            return null;

        var files = Directory.GetFiles(directory);
        var paths = new string[6];

        for (int face = 0; face < 6; face++)
        {
            string? match = null;
            foreach (var file in files)
            {
                string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                if (FaceSuffixes[face].Contains(name))
                {
                    match = file;
                    break;
                }
            }

            if (match == null)
                return null;

            paths[face] = match;
        }

        return LoadFaces(paths);
    }
}
