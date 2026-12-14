using System.Text.Json;

namespace Engine.Tests;

public class EditorSettingsTests
{
    [Fact]
    public void Defaults_HaveSensibleCameraValues()
    {
        var settings = new EditorSettings();
        Assert.Equal(3, settings.EditorCameraPosition.Length);
        Assert.Equal(10f, settings.EditorCameraDistance, 4);
    }

    [Fact]
    public void JsonRoundTrip_PreservesCameraState()
    {
        var settings = new EditorSettings
        {
            EditorCameraPosition = new[] { 1f, 2f, 3f },
            EditorCameraYaw = 1.1f,
            EditorCameraPitch = 0.2f,
            EditorCameraDistance = 15f
        };

        string json = JsonSerializer.Serialize(settings);
        var back = JsonSerializer.Deserialize<EditorSettings>(json)!;

        Assert.Equal(1.1f, back.EditorCameraYaw, 5);
        Assert.Equal(0.2f, back.EditorCameraPitch, 5);
        Assert.Equal(15f, back.EditorCameraDistance, 5);
        AssertExtensions.Vec3(new Vector3(1, 2, 3),
            new Vector3(back.EditorCameraPosition[0], back.EditorCameraPosition[1], back.EditorCameraPosition[2]));
    }

    [Fact]
    public void ClampSamples_AllowsOnlySupportedValues()
    {
        Assert.Equal(1, EditorSettings.ClampSamples(0));
        Assert.Equal(1, EditorSettings.ClampSamples(1));
        Assert.Equal(2, EditorSettings.ClampSamples(2));
        Assert.Equal(4, EditorSettings.ClampSamples(3));
        Assert.Equal(4, EditorSettings.ClampSamples(4));
        Assert.Equal(8, EditorSettings.ClampSamples(100));
    }

    [Fact]
    public void BackgroundColorVector_UsesArray()
    {
        var settings = new EditorSettings { BackgroundColor = new[] { 0.1f, 0.2f, 0.3f, 1f } };
        AssertExtensions.Vec3(new Vector3(0.1f, 0.2f, 0.3f),
            new Vector3(settings.BackgroundColorVector.X, settings.BackgroundColorVector.Y, settings.BackgroundColorVector.Z));
    }
}
