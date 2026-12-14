using Engine.Platform.Sdl;
using ImGuiNET;

namespace Engine.Tests;

public class SdlInputMappingTests
{
    [Theory]
    [InlineData(1, 0)] // left -> left
    [InlineData(2, 2)] // middle -> middle
    [InlineData(3, 1)] // right -> right
    public void MouseButtonToImGui_MapsCorrectly(int sdlButton, int expected)
    {
        Assert.Equal(expected, SdlInputMapping.MouseButtonToImGui(sdlButton));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(5)]
    public void MouseButtonToImGui_Unknown_ReturnsMinusOne(int sdlButton)
    {
        Assert.Equal(-1, SdlInputMapping.MouseButtonToImGui(sdlButton));
    }

    [Fact]
    public void TryMapKey_Letters_LowercaseAndUppercase()
    {
        Assert.True(SdlInputMapping.TryMapKey(97, out var lower));  // 'a'
        Assert.Equal(ImGuiKey.A, lower);

        Assert.True(SdlInputMapping.TryMapKey(65, out var upper));  // 'A'
        Assert.Equal(ImGuiKey.A, upper);

        Assert.True(SdlInputMapping.TryMapKey(122, out var z));     // 'z'
        Assert.Equal(ImGuiKey.Z, z);
    }

    [Fact]
    public void TryMapKey_SpecialKeys()
    {
        Assert.True(SdlInputMapping.TryMapKey(127, out var delete));
        Assert.Equal(ImGuiKey.Delete, delete);

        Assert.True(SdlInputMapping.TryMapKey(1073742048, out var ctrl)); // LCTRL
        Assert.Equal(ImGuiKey.ModCtrl, ctrl);

        Assert.True(SdlInputMapping.TryMapKey(27, out var escape));
        Assert.Equal(ImGuiKey.Escape, escape);
    }

    [Fact]
    public void TryMapKey_Unknown_ReturnsFalse()
    {
        Assert.False(SdlInputMapping.TryMapKey(9999, out _));
    }
}
