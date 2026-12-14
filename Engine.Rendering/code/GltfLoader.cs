using System.IO;
using System.Text.Json;

namespace Engine.Rendering;

/// <summary>
/// Минимальный загрузчик glTF (.gltf с base64 data-URI буферами): POSITION/NORMAL/TEXCOORD_0/indices.
/// Все примитивы всех мешей объединяются в один <see cref="MeshData"/>.
/// </summary>
public static class GltfLoader
{
    public static MeshData? Load(string path)
        => File.Exists(path) ? Parse(File.ReadAllText(path)) : null;

    public static MeshData? Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var buffers = ReadBuffers(root);
        if (buffers.Count == 0 || !root.TryGetProperty("meshes", out var meshes))
            return null;

        var vertices = new List<Vertex>();
        var indices = new List<uint>();

        foreach (var mesh in meshes.EnumerateArray())
        {
            if (!mesh.TryGetProperty("primitives", out var primitives))
                continue;

            foreach (var primitive in primitives.EnumerateArray())
            {
                if (!primitive.TryGetProperty("attributes", out var attributes) ||
                    !attributes.TryGetProperty("POSITION", out var positionAccessor))
                    continue;

                var positions = ReadVec3(root, buffers, positionAccessor.GetInt32());
                if (positions == null)
                    continue;

                var normals = attributes.TryGetProperty("NORMAL", out var n) ? ReadVec3(root, buffers, n.GetInt32()) : null;
                var uvs = attributes.TryGetProperty("TEXCOORD_0", out var t) ? ReadVec2(root, buffers, t.GetInt32()) : null;

                uint baseIndex = (uint)vertices.Count;
                for (int i = 0; i < positions.Count; i++)
                {
                    var normal = normals != null && i < normals.Count ? normals[i] : Vector3.UnitY;
                    var uv = uvs != null && i < uvs.Count ? uvs[i] : Vector2.Zero;
                    vertices.Add(new Vertex(positions[i], normal, uv, Vector3.One));
                }

                if (primitive.TryGetProperty("indices", out var indexAccessor))
                {
                    var primitiveIndices = ReadIndices(root, buffers, indexAccessor.GetInt32());
                    if (primitiveIndices != null)
                        foreach (var index in primitiveIndices)
                            indices.Add(baseIndex + index);
                }
                else
                {
                    for (uint i = 0; i < positions.Count; i++)
                        indices.Add(baseIndex + i);
                }
            }
        }

        return vertices.Count == 0 ? null : new MeshData(vertices.ToArray(), indices.ToArray());
    }

    private static List<byte[]> ReadBuffers(JsonElement root)
    {
        var buffers = new List<byte[]>();
        if (!root.TryGetProperty("buffers", out var array))
            return buffers;

        foreach (var buffer in array.EnumerateArray())
        {
            if (buffer.TryGetProperty("uri", out var uri) && uri.GetString() is { } text && text.StartsWith("data:"))
            {
                int comma = text.IndexOf(',');
                buffers.Add(comma >= 0 ? Convert.FromBase64String(text[(comma + 1)..]) : Array.Empty<byte>());
            }
            else
            {
                buffers.Add(Array.Empty<byte>());
            }
        }

        return buffers;
    }

    private static List<Vector3>? ReadVec3(JsonElement root, List<byte[]> buffers, int accessorIndex)
    {
        if (!TryReadAccessor(root, buffers, accessorIndex, 12, out var data, out int count))
            return null;

        var result = new List<Vector3>(count);
        for (int i = 0; i < count; i++)
            result.Add(new Vector3(BitConverter.ToSingle(data, i * 12), BitConverter.ToSingle(data, i * 12 + 4), BitConverter.ToSingle(data, i * 12 + 8)));
        return result;
    }

    private static List<Vector2>? ReadVec2(JsonElement root, List<byte[]> buffers, int accessorIndex)
    {
        if (!TryReadAccessor(root, buffers, accessorIndex, 8, out var data, out int count))
            return null;

        var result = new List<Vector2>(count);
        for (int i = 0; i < count; i++)
            result.Add(new Vector2(BitConverter.ToSingle(data, i * 8), BitConverter.ToSingle(data, i * 8 + 4)));
        return result;
    }

    private static List<uint>? ReadIndices(JsonElement root, List<byte[]> buffers, int accessorIndex)
    {
        int componentType = root.GetProperty("accessors")[accessorIndex].GetProperty("componentType").GetInt32();
        int size = componentType switch { 5121 => 1, 5123 => 2, 5125 => 4, _ => 0 };
        if (size == 0 || !TryReadAccessor(root, buffers, accessorIndex, size, out var data, out int count))
            return null;

        var result = new List<uint>(count);
        for (int i = 0; i < count; i++)
        {
            result.Add(size switch
            {
                1 => data[i],
                2 => (uint)(data[i * 2] | (data[i * 2 + 1] << 8)),
                _ => (uint)(data[i * 4] | (data[i * 4 + 1] << 8) | (data[i * 4 + 2] << 16) | (data[i * 4 + 3] << 24))
            });
        }
        return result;
    }

    private static bool TryReadAccessor(JsonElement root, List<byte[]> buffers, int accessorIndex, int elementSize, out byte[] data, out int count)
    {
        data = Array.Empty<byte>();
        count = 0;

        var accessor = root.GetProperty("accessors")[accessorIndex];
        int bufferViewIndex = accessor.GetProperty("bufferView").GetInt32();
        int accessorOffset = accessor.TryGetProperty("byteOffset", out var ao) ? ao.GetInt32() : 0;
        count = accessor.GetProperty("count").GetInt32();

        var bufferView = root.GetProperty("bufferViews")[bufferViewIndex];
        int bufferIndex = bufferView.GetProperty("buffer").GetInt32();
        int viewOffset = bufferView.TryGetProperty("byteOffset", out var vo) ? vo.GetInt32() : 0;

        var buffer = buffers[bufferIndex];
        int start = viewOffset + accessorOffset;
        int total = elementSize * count;
        if (start < 0 || start + total > buffer.Length)
            return false;

        data = new byte[total];
        Array.Copy(buffer, start, data, 0, total);
        return true;
    }
}
