using AskMeFirst.Core.Abstractions;
using AskMeFirst.Picker.Services;
using Xunit;

namespace AskMeFirst.Picker.Tests;

public class WindowPositionProviderTests
{
    [Fact]
    public void CentersOnPrimaryScreen()
    {
        ScreenInfo screens = new([new ScreenBounds(0, 0, 1920, 1080)]);
        FixedScreenProvider screenProvider = new(screens);
        WindowPositionProvider provider = new(screenProvider, new NullCursorLocator());

        WindowPosition pos = provider.Compute(new WindowSize(720, 440));

        Assert.Equal((1920 - 720) / 2, pos.X);
        Assert.Equal((1080 - 440) / 2, pos.Y);
    }

    [Fact]
    public void WindowLargerThanArea_CentersWithNegativeOffsets()
    {
        ScreenInfo screens = new([new ScreenBounds(0, 0, 1000, 800)]);
        FixedScreenProvider screenProvider = new(screens);
        WindowPositionProvider provider = new(screenProvider, new NullCursorLocator());

        WindowPosition pos = provider.Compute(new WindowSize(1200, 900));

        Assert.Equal((1000 - 1200) / 2, pos.X);
        Assert.Equal((800 - 900) / 2, pos.Y);
    }

    [Fact]
    public void EmptyScreensList_UsesFallback()
    {
        ScreenInfo screens = new([]);
        FixedScreenProvider screenProvider = new(screens);
        WindowPositionProvider provider = new(screenProvider, new NullCursorLocator());

        WindowPosition pos = provider.Compute(new WindowSize(720, 440));

        Assert.Equal((1920 - 720) / 2, pos.X);
        Assert.Equal((1080 - 440) / 2, pos.Y);
    }

    [Fact]
    public void MultiScreen_UsesPrimaryScreen()
    {
        ScreenInfo screens = new(
        [
            new ScreenBounds(1920, 0, 2560, 1440, IsPrimary: false),
            new ScreenBounds(0, 0, 1920, 1080, IsPrimary: true),
        ]);
        FixedScreenProvider screenProvider = new(screens);
        WindowPositionProvider provider = new(screenProvider, new NullCursorLocator());

        WindowPosition pos = provider.Compute(new WindowSize(720, 440));

        Assert.Equal((1920 - 720) / 2, pos.X);
        Assert.Equal((1080 - 440) / 2, pos.Y);
    }

    [Fact]
    public void PlacesTheOpenWithHeadingUnderThePointer()
    {
        WindowPosition pos = ComputeAt(new CursorPosition(1000, 500), new ScreenBounds(0, 0, 1920, 1080));

        Assert.Equal(new WindowPosition(900, 396), pos);
    }

    [Theory]
    [InlineData(1919, 1079, 1200, 608)]
    [InlineData(0, 0, 0, 0)]
    public void NearAnEdge_StaysFullyOnScreen(int x, int y, int expectedX, int expectedY)
    {
        WindowPosition pos = ComputeAt(new CursorPosition(x, y), new ScreenBounds(0, 0, 1920, 1080));

        Assert.Equal(new WindowPosition(expectedX, expectedY), pos);
    }

    [Fact]
    public void UsesTheScreenAndScalingUnderThePointer()
    {
        WindowPosition pos = ComputeAt(
            new CursorPosition(-1000, 900),
            new ScreenBounds(0, 0, 1920, 1080),
            new ScreenBounds(-2560, 0, 2560, 1440, IsPrimary: false, Scaling: 2));

        Assert.Equal(new WindowPosition(-1440, 496), pos);
    }

    [Fact]
    public void PointerOverTheTaskbar_StaysOnThatScreen()
    {
        WindowPosition pos = ComputeAt(
            new CursorPosition(2500, 1070),
            new ScreenBounds(0, 0, 1920, 1032),
            new ScreenBounds(1920, 0, 1920, 1032, IsPrimary: false));

        Assert.Equal(new WindowPosition(2400, 560), pos);
    }

    private static WindowPosition ComputeAt(CursorPosition pointer, params ScreenBounds[] screens)
    {
        WindowPositionProvider provider = new(new FixedScreenProvider(new ScreenInfo(screens)), new FixedCursorLocator(pointer));
        return provider.Compute(new WindowSize(720, 440));
    }
}
