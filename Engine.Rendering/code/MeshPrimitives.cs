namespace Engine.Rendering;

/// <summary>
/// Встроенные примитивы (пока — куб с цветом по граням, как в исходном демо).
/// </summary>
public static class MeshPrimitives
{
    public static MeshData Cube()
    {
        var vertices = new Vertex[]
        {
            // -Z (красный)
            V(-1,-1,-1, 0,0,-1, 1,0,0), V(-1, 1,-1, 0,0,-1, 1,0,0), V( 1, 1,-1, 0,0,-1, 1,0,0), V( 1,-1,-1, 0,0,-1, 1,0,0),
            // +Z (зелёный)
            V(-1,-1, 1, 0,0, 1, 0,1,0), V( 1,-1, 1, 0,0, 1, 0,1,0), V( 1, 1, 1, 0,0, 1, 0,1,0), V(-1, 1, 1, 0,0, 1, 0,1,0),
            // +Y (синий)
            V(-1, 1,-1, 0,1, 0, 0,0,1), V(-1, 1, 1, 0,1, 0, 0,0,1), V( 1, 1, 1, 0,1, 0, 0,0,1), V( 1, 1,-1, 0,1, 0, 0,0,1),
            // -Y (жёлтый)
            V(-1,-1,-1, 0,-1,0, 1,1,0), V( 1,-1,-1, 0,-1,0, 1,1,0), V( 1,-1, 1, 0,-1,0, 1,1,0), V(-1,-1, 1, 0,-1,0, 1,1,0),
            // -X (пурпурный)
            V(-1,-1,-1, -1,0,0, 1,0,1), V(-1,-1, 1, -1,0,0, 1,0,1), V(-1, 1, 1, -1,0,0, 1,0,1), V(-1, 1,-1, -1,0,0, 1,0,1),
            // +X (голубой)
            V( 1,-1,-1, 1,0,0, 0,1,1), V( 1, 1,-1, 1,0,0, 0,1,1), V( 1, 1, 1, 1,0,0, 0,1,1), V( 1,-1, 1, 1,0,0, 0,1,1),
        };

        var indices = new uint[]
        {
            0,1,2, 0,2,3,      4,5,6, 4,6,7,      8,9,10, 8,10,11,
            12,13,14, 12,14,15, 16,17,18, 16,18,19, 20,21,22, 20,22,23
        };

        return new MeshData(vertices, indices);
    }

    /// <summary>Плоскость в XZ (нормаль +Y), центрированная в начале координат.</summary>
    public static MeshData Plane(int xSegments = 1, int zSegments = 1, float sizeX = 1f, float sizeZ = 1f)
    {
        xSegments = Math.Max(1, xSegments);
        zSegments = Math.Max(1, zSegments);

        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var color = new Vector3(0.8f);

        for (int z = 0; z <= zSegments; z++)
        {
            float fz = (float)z / zSegments;
            for (int x = 0; x <= xSegments; x++)
            {
                float fx = (float)x / xSegments;
                vertices.Add(new Vertex(
                    new Vector3((fx - 0.5f) * sizeX, 0f, (fz - 0.5f) * sizeZ),
                    Vector3.UnitY,
                    new Vector2(fx, fz),
                    color));
            }
        }

        int stride = xSegments + 1;
        for (int z = 0; z < zSegments; z++)
        {
            for (int x = 0; x < xSegments; x++)
            {
                uint i0 = (uint)(z * stride + x);
                uint i1 = (uint)(z * stride + x + 1);
                uint i2 = (uint)((z + 1) * stride + x);
                uint i3 = (uint)((z + 1) * stride + x + 1);

                indices.Add(i0); indices.Add(i2); indices.Add(i1);
                indices.Add(i1); indices.Add(i2); indices.Add(i3);
            }
        }

        return new MeshData(vertices.ToArray(), indices.ToArray());
    }

    /// <summary>UV-сфера радиуса <paramref name="radius"/>.</summary>
    public static MeshData Sphere(float radius = 1f, int stacks = 24, int slices = 24)
    {
        stacks = Math.Max(2, stacks);
        slices = Math.Max(3, slices);

        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var color = new Vector3(0.55f, 0.7f, 0.9f);

        for (int i = 0; i <= stacks; i++)
        {
            float phi = MathF.PI * i / stacks;
            float y = MathF.Cos(phi);
            float ringRadius = MathF.Sin(phi);

            for (int j = 0; j <= slices; j++)
            {
                float theta = 2f * MathF.PI * j / slices;
                var normal = new Vector3(ringRadius * MathF.Cos(theta), y, ringRadius * MathF.Sin(theta));
                vertices.Add(new Vertex(
                    normal * radius,
                    normal,
                    new Vector2((float)j / slices, (float)i / stacks),
                    color));
            }
        }

        int rowStride = slices + 1;
        for (int i = 0; i < stacks; i++)
        {
            for (int j = 0; j < slices; j++)
            {
                uint a = (uint)(i * rowStride + j);
                uint b = (uint)(i * rowStride + j + 1);
                uint c = (uint)((i + 1) * rowStride + j);
                uint d = (uint)((i + 1) * rowStride + j + 1);

                indices.Add(a); indices.Add(c); indices.Add(b);
                indices.Add(b); indices.Add(c); indices.Add(d);
            }
        }

        return new MeshData(vertices.ToArray(), indices.ToArray());
    }

    /// <summary>Цилиндр вдоль оси Y, центрированный в начале координат.</summary>
    public static MeshData Cylinder(float radius = 1f, float height = 2f, int segments = 24)
    {
        segments = Math.Max(3, segments);

        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var color = new Vector3(0.75f, 0.75f, 0.7f);
        float halfHeight = height * 0.5f;

        // Боковая поверхность
        for (int j = 0; j <= segments; j++)
        {
            float theta = 2f * MathF.PI * j / segments;
            float x = MathF.Cos(theta);
            float z = MathF.Sin(theta);
            var normal = new Vector3(x, 0f, z);

            vertices.Add(new Vertex(new Vector3(x * radius, halfHeight, z * radius), normal, new Vector2((float)j / segments, 0f), color));
            vertices.Add(new Vertex(new Vector3(x * radius, -halfHeight, z * radius), normal, new Vector2((float)j / segments, 1f), color));
        }

        for (int j = 0; j < segments; j++)
        {
            uint top0 = (uint)(j * 2);
            uint bottom0 = (uint)(j * 2 + 1);
            uint top1 = (uint)((j + 1) * 2);
            uint bottom1 = (uint)((j + 1) * 2 + 1);

            indices.Add(top0); indices.Add(bottom0); indices.Add(top1);
            indices.Add(top1); indices.Add(bottom0); indices.Add(bottom1);
        }

        AddCap(vertices, indices, radius, halfHeight, segments, up: true, color);
        AddCap(vertices, indices, radius, -halfHeight, segments, up: false, color);

        return new MeshData(vertices.ToArray(), indices.ToArray());
    }

    private static void AddCap(List<Vertex> vertices, List<uint> indices, float radius, float y, int segments, bool up, Vector3 color)
    {
        var normal = up ? Vector3.UnitY : -Vector3.UnitY;

        uint center = (uint)vertices.Count;
        vertices.Add(new Vertex(new Vector3(0f, y, 0f), normal, new Vector2(0.5f, 0.5f), color));

        uint ringStart = (uint)vertices.Count;
        for (int j = 0; j <= segments; j++)
        {
            float theta = 2f * MathF.PI * j / segments;
            float x = MathF.Cos(theta);
            float z = MathF.Sin(theta);
            vertices.Add(new Vertex(new Vector3(x * radius, y, z * radius), normal, new Vector2(0.5f + 0.5f * x, 0.5f + 0.5f * z), color));
        }

        for (int j = 0; j < segments; j++)
        {
            indices.Add(center);
            indices.Add(ringStart + (uint)j);
            indices.Add(ringStart + (uint)j + 1);
        }
    }

    /// <summary>
    /// Осевая сетка в плоскости XZ (линии, топология LineList). Ось X — красная, ось Z — синяя.
    /// </summary>
    public static MeshData Grid(int halfLines = 20, float step = 1f, float y = 0f)
    {
        halfLines = Math.Max(1, halfLines);
        float extent = halfLines * step;

        var axisX = new Vector3(0.85f, 0.30f, 0.30f);
        var axisZ = new Vector3(0.35f, 0.50f, 0.95f);
        var minor = new Vector3(0.35f, 0.35f, 0.38f);

        var vertices = new List<Vertex>();
        var indices = new List<uint>();

        for (int i = -halfLines; i <= halfLines; i++)
        {
            float offset = i * step;

            // линия вдоль Z при x = offset (i==0 -> ось Z)
            AddLine(vertices, indices, new Vector3(offset, y, -extent), new Vector3(offset, y, extent), i == 0 ? axisZ : minor);
            // линия вдоль X при z = offset (i==0 -> ось X)
            AddLine(vertices, indices, new Vector3(-extent, y, offset), new Vector3(extent, y, offset), i == 0 ? axisX : minor);
        }

        return new MeshData(vertices.ToArray(), indices.ToArray());
    }

    private static void AddLine(List<Vertex> vertices, List<uint> indices, Vector3 a, Vector3 b, Vector3 color)
    {
        uint start = (uint)vertices.Count;
        vertices.Add(new Vertex(a, Vector3.UnitY, Vector2.Zero, color));
        vertices.Add(new Vertex(b, Vector3.UnitY, Vector2.Zero, color));
        indices.Add(start);
        indices.Add(start + 1);
    }

    private static Vertex V(float px, float py, float pz, float nx, float ny, float nz, float cr, float cg, float cb)
        => new(new Vector3(px, py, pz), new Vector3(nx, ny, nz), Vector2.Zero, new Vector3(cr, cg, cb));
}
