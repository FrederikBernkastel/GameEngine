using System.Globalization;
using System.IO;

namespace Engine.Rendering;

/// <summary>
/// Минимальный OBJ-загрузчик: v/vt/vn/f, триангуляция полигонов (веером), кэш вершин по (p/t/n).
/// Возвращает единый <see cref="MeshData"/> (все объекты объединяются).
/// </summary>
public static class ObjLoader
{
    public static MeshData? Load(string path)
        => File.Exists(path) ? Parse(File.ReadAllText(path)) : null;

    public static MeshData? Parse(string text)
    {
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var texcoords = new List<Vector2>();

        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var cache = new Dictionary<(int, int, int), uint>();

        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;

            var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                continue;

            switch (parts[0])
            {
                case "v" when parts.Length >= 4:
                    positions.Add(new Vector3(ParseFloat(parts[1]), ParseFloat(parts[2]), ParseFloat(parts[3])));
                    break;
                case "vn" when parts.Length >= 4:
                    normals.Add(new Vector3(ParseFloat(parts[1]), ParseFloat(parts[2]), ParseFloat(parts[3])));
                    break;
                case "vt" when parts.Length >= 3:
                    texcoords.Add(new Vector2(ParseFloat(parts[1]), ParseFloat(parts[2])));
                    break;
                case "f" when parts.Length >= 4:
                    AddFace(parts, positions, normals, texcoords, vertices, indices, cache);
                    break;
            }
        }

        return vertices.Count == 0 ? null : new MeshData(vertices.ToArray(), indices.ToArray());
    }

    private static void AddFace(string[] parts, List<Vector3> positions, List<Vector3> normals, List<Vector2> texcoords,
        List<Vertex> vertices, List<uint> indices, Dictionary<(int, int, int), uint> cache)
    {
        uint first = GetOrAdd(parts[1], positions, normals, texcoords, vertices, cache);
        for (int i = 2; i < parts.Length - 1; i++)
        {
            uint b = GetOrAdd(parts[i], positions, normals, texcoords, vertices, cache);
            uint c = GetOrAdd(parts[i + 1], positions, normals, texcoords, vertices, cache);
            indices.Add(first);
            indices.Add(b);
            indices.Add(c);
        }
    }

    private static uint GetOrAdd(string token, List<Vector3> positions, List<Vector3> normals, List<Vector2> texcoords,
        List<Vertex> vertices, Dictionary<(int, int, int), uint> cache)
    {
        var key = ParseReference(token, positions.Count, texcoords.Count, normals.Count);
        if (cache.TryGetValue(key, out uint existing))
            return existing;

        var position = key.Item1 >= 0 ? positions[key.Item1] : Vector3.Zero;
        var uv = key.Item2 >= 0 ? texcoords[key.Item2] : Vector2.Zero;
        var normal = key.Item3 >= 0 ? normals[key.Item3] : Vector3.UnitY;

        uint index = (uint)vertices.Count;
        vertices.Add(new Vertex(position, normal, uv, Vector3.One));
        cache[key] = index;
        return index;
    }

    private static (int, int, int) ParseReference(string token, int positionCount, int texcoordCount, int normalCount)
    {
        var parts = token.Split('/');
        return (
            ParseIndex(parts, 0, positionCount),
            ParseIndex(parts, 1, texcoordCount),
            ParseIndex(parts, 2, normalCount));
    }

    private static int ParseIndex(string[] parts, int slot, int count)
    {
        if (slot >= parts.Length || parts[slot].Length == 0)
            return -1;
        if (!int.TryParse(parts[slot], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            return -1;

        // OBJ нумерует с 1; отрицательные — относительно конца списка.
        return value > 0 ? value - 1 : value < 0 ? count + value : -1;
    }

    private static float ParseFloat(string text)
        => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : 0f;
}
