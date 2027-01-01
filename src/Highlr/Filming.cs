namespace Highlr;

/// <summary>
/// Sees to the camera of a stream: whether it's on it. One that gives no picture is opened again after a while: another program had it, say, and OBS itself
/// tries only once.
/// </summary>
public sealed class Filming
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(8); // some take long to wake up

    private TimeSpan? since; // no picture, in the stream

    /// <summary>Whether it's on the stream.</summary>
    public bool On { get; private set; }

    /// <summary>How often it was opened again. Every other time it's opened as it likes itself: not each has the size that a page asks for.</summary>
    public int Tries { get; set; }

    /// <summary>One look at it, at a time in the stream: whether it can be there now, and whether it gives no picture.</summary>
    public void Look(bool there, bool blind, TimeSpan at)
    {
        On = there;
        if (!there || !blind)
        {
            since = null;
        }
        else if (at - (since ??= at) >= Patience)
        {
            (Tries, since) = (Tries + 1, at);
        }
    }

    /// <summary>A setup as OBS is to have it now: without the camera while that's off, or with it as it's to be opened.</summary>
    public Setup In(Setup setup) => setup.Camera is not { } camera ? setup : setup with
    {
        Sources = [.. setup.Sources.Where(source => On || source != camera).Select(source => source == camera && Tries % 2 == 1 ? AsItLikes(source) : source)],
    };

    private static Source AsItLikes(Source camera)
    {
        var settings = camera.Settings.DeepClone().AsObject();
        settings["res_type"] = 0; // whatever size it has
        return camera with { Settings = settings };
    }
}
