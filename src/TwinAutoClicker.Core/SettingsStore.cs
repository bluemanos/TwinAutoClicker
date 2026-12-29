using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace TwinAutoClicker.Core;

public sealed class SettingsStore
{
    private static readonly DataContractJsonSerializer Serializer = new(typeof(AppSettings));

    public SettingsStore(string path) => Path = path;

    public string Path { get; }

    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TwinAutoClicker",
        "settings.json");

    /// <summary>Loads the settings, falling back to defaults when the file is missing or unreadable.</summary>
    public AppSettings Load()
    {
        try
        {
            using var stream = File.OpenRead(Path);
            if (Serializer.ReadObject(stream) is AppSettings settings)
            {
                return settings.Normalized();
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SerializationException)
        {
            // Settings are a convenience: a missing or damaged file must not stop the program.
        }

        return AppSettings.CreateDefault();
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);

        // Write to a side file first so that a crash never leaves a half-written settings file.
        var temporary = Path + ".tmp";
        using (var stream = File.Create(temporary))
        using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), false, true))
        {
            Serializer.WriteObject(writer, settings);
        }

        if (File.Exists(Path))
        {
            File.Replace(temporary, Path, null);
        }
        else
        {
            File.Move(temporary, Path);
        }
    }
}
