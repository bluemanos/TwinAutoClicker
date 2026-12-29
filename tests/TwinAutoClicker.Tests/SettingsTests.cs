using System;
using System.IO;
using TwinAutoClicker.Core;
using Xunit;

namespace TwinAutoClicker.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly SettingsStore _store;

    public SettingsTests() => _store = new SettingsStore(Path.Combine(_directory, "settings.json"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Fact]
    public void Missing_file_gives_defaults() => AssertDefaults(_store.Load());

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("{\"ProfileA\":{\"Hours\":\"many\"}}")]
    [InlineData("{}")]
    public void Damaged_file_gives_defaults(string content)
    {
        Write(content);
        AssertDefaults(_store.Load());
    }

    [Fact]
    public void Saved_settings_are_loaded_back()
    {
        var hotkey = new Hotkey(0x77, HotkeyModifiers.Control | HotkeyModifiers.Shift);
        var settings = AppSettings.CreateDefault();
        settings.ProfileB = new ProfileSettings
        {
            Enabled = false,
            Hours = 1,
            Minutes = 2,
            Seconds = 3,
            Milliseconds = 4,
            RandomIntervalMs = 5,
            PositionMode = PositionMode.Fixed,
            X = -6,
            Y = 7,
            RandomPositionPx = 8,
            Button = ClickButton.Middle,
            ClickType = ClickType.Double,
            Hotkey = hotkey,
        };

        _store.Save(AppSettings.CreateDefault());
        _store.Save(settings);
        var b = _store.Load().ProfileB!;

        Assert.Equal((1, 2, 3, 4, 5), (b.Hours, b.Minutes, b.Seconds, b.Milliseconds, b.RandomIntervalMs));
        Assert.Equal((PositionMode.Fixed, -6, 7, 8), (b.PositionMode, b.X, b.Y, b.RandomPositionPx));
        Assert.Equal((ClickButton.Middle, ClickType.Double), (b.Button, b.ClickType));
        Assert.Equal(hotkey, b.Hotkey);
        Assert.False(b.Enabled);
        Assert.Single(Directory.GetFiles(_directory));
    }

    [Fact]
    public void Fields_missing_from_the_file_get_defaults()
    {
        Write("{\"ProfileA\":{\"Seconds\":5}}");
        var a = _store.Load().ProfileA!;
        Assert.Equal(5, a.Seconds);
        Assert.Equal(100, a.Milliseconds);
        Assert.True(a.Enabled);
        Assert.Equal(new Hotkey(Hotkey.F6), a.Hotkey);
    }

    [Fact]
    public void Out_of_range_values_are_corrected()
    {
        Write("{\"ProfileA\":{\"Hours\":-1,\"Minutes\":500,\"RandomPositionPx\":-3,\"Button\":42,"
            + "\"Hotkey\":{\"KeyCode\":0,\"Modifiers\":0}}}");
        var a = _store.Load().ProfileA!;
        Assert.Equal((0, 59, 0), (a.Hours, a.Minutes, a.RandomPositionPx));
        Assert.Equal(ClickButton.Left, a.Button);
        Assert.Equal(new Hotkey(Hotkey.F6), a.Hotkey);
    }

    [Theory]
    [InlineData(Hotkey.F6, Hotkey.F7)]
    [InlineData(Hotkey.F7, Hotkey.F6)]
    [InlineData(0x41, Hotkey.F7)]
    public void Profiles_never_share_a_hotkey(int shared, int expectedB)
    {
        var settings = new AppSettings
        {
            ProfileA = new ProfileSettings { Hotkey = new Hotkey(shared) },
            ProfileB = new ProfileSettings { Hotkey = new Hotkey(shared) },
        }.Normalized();
        Assert.Equal(new Hotkey(shared), settings.ProfileA!.Hotkey);
        Assert.Equal(new Hotkey(expectedB), settings.ProfileB!.Hotkey);
    }

    [Fact]
    public void Disabled_profile_may_keep_the_same_hotkey()
    {
        var settings = new AppSettings
        {
            ProfileA = new ProfileSettings { Hotkey = new Hotkey(Hotkey.F7) },
            ProfileB = new ProfileSettings { Hotkey = new Hotkey(Hotkey.F7), Enabled = false },
        }.Normalized();
        Assert.Equal(new Hotkey(Hotkey.F7), settings.ProfileA!.Hotkey);
        Assert.Equal(new Hotkey(Hotkey.F7), settings.ProfileB!.Hotkey);
    }

    [Fact]
    public void Same_key_with_different_modifiers_is_a_different_hotkey() =>
        Assert.NotEqual(new Hotkey(Hotkey.F6), new Hotkey(Hotkey.F6, HotkeyModifiers.Control));

    private static void AssertDefaults(AppSettings settings)
    {
        Assert.Equal(new Hotkey(Hotkey.F6), settings.ProfileA!.Hotkey);
        Assert.Equal(new Hotkey(Hotkey.F7), settings.ProfileB!.Hotkey);
        Assert.True(settings.ProfileA.Enabled && settings.ProfileB.Enabled);
        Assert.Equal(100, settings.ProfileA.IntervalMs);
        Assert.Equal(PositionMode.CurrentCursor, settings.ProfileA.PositionMode);
    }

    private void Write(string content)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_store.Path, content);
    }
}
