using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

public sealed class ProfileStore(string directory)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };
    public string Path => System.IO.Path.Combine(directory, "profile.json");
    public string Backup => Path + ".bak";
    public bool Exists => File.Exists(Path) || File.Exists(Backup);
    public string Error { get; private set; } = "";

    public Profile? Read(bool backup = false)
    {
        try
        {
            Error = "";
            return Profile.Restore(JsonSerializer.Deserialize<ProfileData>(File.ReadAllText(backup ? Backup : Path), Json)!);
        }
        catch (Exception error) { Error = error.Message; return null; }
    }

    public bool Save(Profile profile, bool create = false, bool recover = false)
    {
        string temp = Path + ".tmp";
        try
        {
            Error = "";
            if (create && Exists) throw new IOException("A profile already exists");
            Directory.CreateDirectory(directory);
            var data = profile.Capture();
            Profile.Restore(data);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(data, Json);
            // An unchanged hub exit should not displace the last distinct backup.
            if (!recover && File.Exists(Path) && File.ReadAllBytes(Path).AsSpan().SequenceEqual(bytes)) return true;
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes);
                file.Flush(true);
            }
            if (File.Exists(Path))
            {
                if (!recover && Read()?.Id != profile.Id) throw new IOException("Existing save changed or unreadable");
                if (!recover)
                {
                    using var old = JsonDocument.Parse(File.ReadAllBytes(Path));
                    int version = old.RootElement.GetProperty("Version").GetInt32();
                    if (version < Profile.Version)
                    {
                        string archive = Path + $".v{version}-{profile.Id}.bak";
                        if (!File.Exists(archive)) File.Copy(Path,archive);
                    }
                }
                File.Replace(temp, Path, recover ? Path + ".invalid-" + Guid.NewGuid() : Backup);
            }
            else File.Move(temp, Path);
            return true;
        }
        catch (Exception error) { Error = error.Message; return false; }
    }
}
