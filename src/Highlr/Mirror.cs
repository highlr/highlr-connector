using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;

namespace Highlr;

/// <summary>
/// The player's own camera in a page, in the box where they place it on their stream's picture. The browser in the window gives the site's page their camera
/// once they say yes in the app, until that box closes, and then takes it back, whether the page lets go of it or not. Else no page gets it, nor ever the
/// microphone.
/// </summary>
internal sealed partial class Mirror(Site site, CoreWebView2 browser)
{
    private const string Films = "video_capture.mojom.VideoCaptureService"; // what does that in a browser: a program of its own, each browser has one
    private const uint LimitedInformation = 0x1000;
    private const int CommandLine = 60;

    private bool on;
    private int closed; // how often

    /// <summary>Whether the page may have it from now on, as the player says. An answer that comes after this was closed again is for nothing.</summary>
    public async Task<bool> OpenAsync(Task<bool> yes)
    {
        Close();
        var before = closed;
        return on = await yes && closed == before;
    }

    /// <summary>
    /// Takes it back: OBS can have it then, as Windows gives a camera to one program at a time. A permission alone can't be taken back from a page that films
    /// already, so the program that does it for the page is ended.
    /// </summary>
    public void Close()
    {
        closed++;
        if (!on)
        {
            return;
        }

        on = false;
        try
        {
            foreach (var helper in browser.Environment.GetProcessInfos().Where(helper => helper.Kind == CoreWebView2ProcessKind.Utility))
            {
                if (StartedWith(helper.ProcessId).Contains(Films, StringComparison.Ordinal))
                {
                    using var it = Process.GetProcessById(helper.ProcessId);
                    it.Kill();
                }
            }
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or COMException or Win32Exception)
        {
            // it's gone, or the whole browser
        }
    }

    /// <summary>A page wants the camera, or the microphone. The browser keeps nothing of what it gets, so this is asked each time.</summary>
    public void Permit(object? sender, CoreWebView2PermissionRequestedEventArgs asked)
    {
        if (asked.PermissionKind is not (CoreWebView2PermissionKind.Camera or CoreWebView2PermissionKind.Microphone))
        {
            return;
        }

        asked.State = CoreWebView2PermissionState.Deny; // first: an old browser doesn't know the next
        asked.SavesInProfile = false;
        if (on && asked.PermissionKind == CoreWebView2PermissionKind.Camera && site.Owns(asked.Uri))
        {
            asked.State = CoreWebView2PermissionState.Allow;
        }
    }

    /// <summary>The words a program was started with; "" when it's gone.</summary>
    private static unsafe string StartedWith(int id)
    {
        var process = OpenProcess(LimitedInformation, false, id);
        _ = NtQueryInformationProcess(process, CommandLine, null, 0, out var size);
        var room = new byte[size];
        fixed (byte* words = room)
        {
            var found = size > 0 && NtQueryInformationProcess(process, CommandLine, words, size, out _) == 0;
            CloseHandle(process);
            return found ? new string(*(char**)(words + 8), 0, *(ushort*)words / 2) : ""; // a UNICODE_STRING: how many bytes, then where
        }
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("ntdll.dll")]
    private static unsafe partial int NtQueryInformationProcess(nint process, int what, byte* room, int size, out int needed);
}
