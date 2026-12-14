namespace Engine.Tests;

public class SkyboxLoaderTests
{
    [Fact]
    public void LoadFromDirectory_FindsFacesBySuffix()
    {
        string directory = Path.Combine(Path.GetTempPath(), "skybox_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var name in new[] { "px", "nx", "py", "ny", "pz", "nz" })
                File.WriteAllBytes(Path.Combine(directory, name + ".bmp"), MakeBmp24(2, 2));

            var skybox = SkyboxLoader.LoadFromDirectory(directory);

            Assert.NotNull(skybox);
            Assert.Equal(2, skybox!.FaceSize);
            Assert.Equal(6, skybox.Faces.Length);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void LoadFromDirectory_MissingFaces_ReturnsNull()
    {
        string directory = Path.Combine(Path.GetTempPath(), "skybox_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllBytes(Path.Combine(directory, "px.bmp"), MakeBmp24(2, 2));
            Assert.Null(SkyboxLoader.LoadFromDirectory(directory));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void LoadFaces_RequiresSixPaths()
        => Assert.Null(SkyboxLoader.LoadFaces(new[] { "a.bmp" }));

    private static byte[] MakeBmp24(int width, int height)
    {
        int rowSize = (width * 3 + 3) / 4 * 4;
        int dataSize = rowSize * height;
        var bytes = new byte[54 + dataSize];
        bytes[0] = (byte)'B';
        bytes[1] = (byte)'M';
        WriteInt32(bytes, 2, 54 + dataSize);
        WriteInt32(bytes, 10, 54);
        WriteInt32(bytes, 14, 40);
        WriteInt32(bytes, 18, width);
        WriteInt32(bytes, 22, height);
        bytes[26] = 1;
        bytes[28] = 24;
        WriteInt32(bytes, 34, dataSize);
        for (int i = 54; i < bytes.Length; i++)
            bytes[i] = 0x80;
        return bytes;
    }

    private static void WriteInt32(byte[] bytes, int offset, int value)
    {
        bytes[offset] = (byte)value;
        bytes[offset + 1] = (byte)(value >> 8);
        bytes[offset + 2] = (byte)(value >> 16);
        bytes[offset + 3] = (byte)(value >> 24);
    }
}
