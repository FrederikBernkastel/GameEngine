namespace Engine.Rendering;

/// <summary>Процедурная кубическая карта (градиент неба) — чистая функция, тестируема без GPU.</summary>
public static class SkyboxFactory
{
    public static SkyboxData CreateGradient(int faceSize, Vector3 topColor, Vector3 bottomColor)
    {
        faceSize = Math.Max(1, faceSize);
        float denominator = faceSize > 1 ? faceSize - 1 : 1;

        var faces = new TextureData[6];
        for (int face = 0; face < 6; face++)
        {
            var pixels = new byte[faceSize * faceSize * 4];
            for (int y = 0; y < faceSize; y++)
            {
                for (int x = 0; x < faceSize; x++)
                {
                    float u = 2f * x / denominator - 1f;
                    float v = 2f * y / denominator - 1f;
                    var direction = Vector3.Normalize(FaceDirection(face, u, v));

                    float t = Math.Clamp(direction.Y * 0.5f + 0.5f, 0f, 1f); // 0 — низ, 1 — верх
                    var color = Vector3.Lerp(bottomColor, topColor, t);

                    int offset = (y * faceSize + x) * 4;
                    pixels[offset] = Channel(color.X);
                    pixels[offset + 1] = Channel(color.Y);
                    pixels[offset + 2] = Channel(color.Z);
                    pixels[offset + 3] = 255;
                }
            }

            faces[face] = new TextureData(faceSize, faceSize, pixels);
        }

        return new SkyboxData(faceSize, faces);
    }

    private static byte Channel(float value) => (byte)(Math.Clamp(value, 0f, 1f) * 255f + 0.5f);

    private static Vector3 FaceDirection(int face, float u, float v) => face switch
    {
        0 => new Vector3(1f, -v, -u),
        1 => new Vector3(-1f, -v, u),
        2 => new Vector3(u, 1f, v),
        3 => new Vector3(u, -1f, -v),
        4 => new Vector3(u, -v, 1f),
        _ => new Vector3(-u, -v, -1f)
    };
}
