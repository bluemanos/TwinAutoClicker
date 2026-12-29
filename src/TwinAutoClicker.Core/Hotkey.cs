using System;
using System.Runtime.Serialization;

namespace TwinAutoClicker.Core;

/// <summary>Values match the MOD_* flags expected by RegisterHotKey.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
}

[DataContract]
public sealed class Hotkey : IEquatable<Hotkey>
{
    public const int F6 = 0x75;
    public const int F7 = 0x76;

    private const HotkeyModifiers AllModifiers =
        HotkeyModifiers.Alt | HotkeyModifiers.Control | HotkeyModifiers.Shift;

    public Hotkey(int keyCode, HotkeyModifiers modifiers = HotkeyModifiers.None)
    {
        KeyCode = keyCode;
        Modifiers = modifiers;
    }

    /// <summary>Windows virtual-key code.</summary>
    [DataMember]
    public int KeyCode { get; private set; }

    [DataMember]
    public HotkeyModifiers Modifiers { get; private set; }

    public bool IsValid => KeyCode is > 0 and < 0xFF && (Modifiers & ~AllModifiers) == 0;

    public bool Equals(Hotkey? other) =>
        other is not null && KeyCode == other.KeyCode && Modifiers == other.Modifiers;

    public override bool Equals(object? obj) => Equals(obj as Hotkey);

    public override int GetHashCode() => (KeyCode << 3) | (int)Modifiers;
}
