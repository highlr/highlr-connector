using System.Text.Json;

namespace Highlr.Tests;

/// <summary>What the site's Live tab asks of the app, as it does.</summary>
internal static class PageSays
{
    public const string Key = "0123456789abcdef0123456789abcdef";

    public const string Start = """
        {"type": "start", "id": 1798309583214, "server": "rtmps://highlr.example:1936/live", "key": "0123456789abcdef0123456789abcdef", "away": true,
         "setup": {"game": "Fortnite", "picture": {"width": 1920, "height": 1080, "fps": 60, "kbps": 8000}, "follow": 0, "closing": 120, "sources": [
            {"name": "Game", "kind": "game"},
            {"name": "Game sound", "kind": "game sound", "filters": [{"name": "Gain", "kind": "gain_filter", "settings": {"db": -4}}]},
            {"name": "Mic", "kind": "microphone", "device": "{0.0.1.00000000}.{a}", "muted": false, "filters": [
                {"name": "Gain", "kind": "gain_filter", "settings": {"db": -3}},
                {"name": "Room", "kind": "expander_filter", "settings": {"threshold": -42, "ratio": 2, "attack_time": 10, "release_time": 100}},
                {"name": "Whisper", "kind": "upward_compressor_filter", "settings": {"threshold": -15, "ratio": 0.4, "attack_time": 100, "release_time": 100}},
                {"name": "Scream", "kind": "compressor_filter", "settings": {"threshold": -18, "ratio": 10, "attack_time": 3, "release_time": 200, "output_gain": 5.5}},
                {"name": "Limiter", "kind": "limiter_filter", "settings": {"threshold": -6}}]},
            {"name": "Discord", "kind": "program", "program": "Discord"}]}}
        """;

    /// <summary>A camera, as it's in a setup of the page's. Its settings say more than they may.</summary>
    public static readonly Source Camera = Read<Source>("""
        {"name": "Camera", "kind": "camera", "device": "Webcam:{a}", "place": {"x": 0, "y": 0, "width": 476, "height": 260, "fill": true},
         "settings": {"res_type": 1, "resolution": "1280x720", "frame_interval": 333333, "video_device_id": "another", "use_custom_audio_device": false, "audio_device_id": "its own"}}
        """);

    public static readonly Site Site = new(new Uri("https://highlr.example"));
    public static readonly Microphone Headset = new("Headset", "{0.0.1.00000000}.{a}");

    /// <summary>The app reads what a page says like that.</summary>
    public static T Read<T>(string json) => MainWindow.Read<T>(JsonDocument.Parse(json).RootElement);

    /// <summary>That setup, as the page has it.</summary>
    public static Setup Setup => Read<Start>(Start).Setup;

    /// <summary>The same with one source, of those settings and more.</summary>
    public static Setup With(string source) => Setup with { Sources = [Read<Source>(source)] };
}
