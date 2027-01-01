using System.Text.Json;
using System.Text.Json.Nodes;

namespace Highlr;

/// <summary>
/// What's kept on this PC for the next time. The page's settings: the microphone used here, how loud it goes, whatever it needs; the app only holds on to those.
/// And the cameras that the player said yes to (<see cref="Allowed"/>).
/// </summary>
internal static class Kept
{
    /// <summary>The files they're in.</summary>
    public const string Settings = "settings.json", Cameras = "cameras.json";

    private const int Most = 1 << 16;

    /// <summary>What's kept in the app's folder; nothing when it can't be read.</summary>
    public static JsonObject Load(string home, string file = Settings)
    {
        try
        {
            return JsonNode.Parse(File.ReadAllText(Path.Combine(home, file))) as JsonObject ?? [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>Keeps it there, instead of what was. ArgumentException when it's more than settings.</summary>
    public static void Save(string home, JsonObject kept, string file = Settings)
    {
        var all = kept.ToJsonString();
        if (all.Length > Most)
        {
            throw new ArgumentException("that's too much to keep");
        }

        Directory.CreateDirectory(home);
        File.WriteAllText(Path.Combine(home, file), all);
    }
}
