using System.Text.Json;

namespace Highlr;

/// <summary>
/// The cameras that the player said yes to, once for each, in the app itself: whoever gets into the site could say that for them there. No page writes it down
/// here either.
/// </summary>
internal sealed class Allowed(string home)
{
    private Dictionary<string, string> names = Kept.Load(home, Kept.Cameras).ToDictionary(camera => camera.Key, camera => $"{camera.Value}"); // by their ids

    /// <summary>Their ids.</summary>
    public IReadOnlyCollection<string> Ids => names.Keys;

    /// <summary>They said yes to that one.</summary>
    public void Add(Camera camera)
    {
        var all = new Dictionary<string, string>(names) { [camera.Id] = camera.Name };
        Kept.Save(home, JsonSerializer.SerializeToNode(all)!.AsObject(), Kept.Cameras);
        names = all; // not a word more in the old one: what a page hears is put together beside this
    }

    /// <summary>All there are, of those that are plugged in: which of them may be on a stream, and the others that may be but aren't there.</summary>
    public List<Camera> Among(IReadOnlyCollection<Camera> plugged)
    {
        var yes = names;
        var away = yes.Where(one => plugged.All(camera => camera.Id != one.Key)).Select(one => new Camera(one.Value, one.Key) { Allowed = true, There = false });
        return [.. plugged.Select(camera => camera with { Allowed = yes.ContainsKey(camera.Id) }), .. away];
    }
}
