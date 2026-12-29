using System.Runtime.Serialization;

namespace TwinAutoClicker.Core;

[DataContract]
public sealed class AppSettings
{
    [DataMember] public ProfileSettings? ProfileA { get; set; }
    [DataMember] public ProfileSettings? ProfileB { get; set; }

    public static AppSettings CreateDefault() => new AppSettings().Normalized();

    /// <summary>Returns a complete, valid copy whose enabled profiles never share a hotkey.</summary>
    public AppSettings Normalized()
    {
        var f6 = new Hotkey(Hotkey.F6);
        var f7 = new Hotkey(Hotkey.F7);
        var a = (ProfileA ?? new ProfileSettings()).Normalized(f6);
        var b = (ProfileB ?? new ProfileSettings()).Normalized(f7);
        if (a.Enabled && b.Enabled && b.Hotkey!.Equals(a.Hotkey))
        {
            b.Hotkey = f7.Equals(a.Hotkey) ? f6 : f7;
        }

        return new AppSettings { ProfileA = a, ProfileB = b };
    }
}
