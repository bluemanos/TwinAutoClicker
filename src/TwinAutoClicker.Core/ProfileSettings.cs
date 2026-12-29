using System;
using System.Runtime.Serialization;

namespace TwinAutoClicker.Core;

public enum ClickButton
{
    Left,
    Right,
    Middle,
}

public enum ClickType
{
    Single,
    Double,
}

public enum PositionMode
{
    CurrentCursor,
    Fixed,
}

[DataContract]
public sealed class ProfileSettings
{
    public const int MaxHours = 999;
    public const int MaxRandomIntervalMs = 3_600_000;
    public const int MaxRandomPositionPx = 1_000;
    public const int MaxCoordinate = 100_000;

    public ProfileSettings() => SetDefaults();

    /// <summary>A disabled profile leaves its hotkey free for other programs.</summary>
    [DataMember] public bool Enabled { get; set; }

    [DataMember] public int Hours { get; set; }
    [DataMember] public int Minutes { get; set; }
    [DataMember] public int Seconds { get; set; }
    [DataMember] public int Milliseconds { get; set; }
    [DataMember] public int RandomIntervalMs { get; set; }
    [DataMember] public PositionMode PositionMode { get; set; }
    [DataMember] public int X { get; set; }
    [DataMember] public int Y { get; set; }
    [DataMember] public int RandomPositionPx { get; set; }
    [DataMember] public ClickButton Button { get; set; }
    [DataMember] public ClickType ClickType { get; set; }
    [DataMember] public Hotkey? Hotkey { get; set; }

    public long IntervalMs => (((Hours * 60L) + Minutes) * 60L + Seconds) * 1000L + Milliseconds;

    /// <summary>A zero interval means holding the button down instead of clicking repeatedly.</summary>
    public bool IsHold => IntervalMs == 0;

    /// <summary>Returns a copy in which every value is within its allowed range.</summary>
    public ProfileSettings Normalized(Hotkey defaultHotkey) => new()
    {
        Enabled = Enabled,
        Hours = Clamp(Hours, 0, MaxHours),
        Minutes = Clamp(Minutes, 0, 59),
        Seconds = Clamp(Seconds, 0, 59),
        Milliseconds = Clamp(Milliseconds, 0, 999),
        RandomIntervalMs = Clamp(RandomIntervalMs, 0, MaxRandomIntervalMs),
        PositionMode = Enum.IsDefined(typeof(PositionMode), PositionMode) ? PositionMode : PositionMode.CurrentCursor,
        X = Clamp(X, -MaxCoordinate, MaxCoordinate),
        Y = Clamp(Y, -MaxCoordinate, MaxCoordinate),
        RandomPositionPx = Clamp(RandomPositionPx, 0, MaxRandomPositionPx),
        Button = Enum.IsDefined(typeof(ClickButton), Button) ? Button : ClickButton.Left,
        ClickType = Enum.IsDefined(typeof(ClickType), ClickType) ? ClickType : ClickType.Single,
        Hotkey = Hotkey is { IsValid: true } ? Hotkey : defaultHotkey,
    };

    // The serializer skips the constructor, so fields missing from the file need defaults here.
    [OnDeserializing]
    private void OnDeserializing(StreamingContext context) => SetDefaults();

    private void SetDefaults()
    {
        Enabled = true;
        Milliseconds = 100;
    }

    private static int Clamp(int value, int min, int max) => Math.Min(Math.Max(value, min), max);
}
