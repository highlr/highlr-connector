using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Microsoft.Win32;

namespace Highlr;

/// <summary>A microphone: its name, and the id OBS knows it by.</summary>
public sealed record Microphone(string Name, string Id)
{
    /// <summary>Whichever Windows uses.</summary>
    public static readonly Microphone Default = new("Windows' default microphone", "default");
}

/// <summary>A camera: its name, and the id OBS knows it by.</summary>
public sealed record Camera(string Name, string Id)
{
    /// <summary>Whether the player said that it may be on their streams (<see cref="Highlr.Allowed"/>).</summary>
    public bool Allowed { get; init; }

    /// <summary>Whether it's plugged in.</summary>
    public bool There { get; init; } = true;
}

/// <summary>What's in this PC.</summary>
internal static partial class Hardware
{
    private const string Capture = @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Capture";
    private const string EndpointName = "{a45c254e-df1c-4efd-8020-67d146a850e0},2";
    private const string DeviceName = "{b3f8fa53-0004-438e-9003-51a46e139bfc},6";
    private const string Displays = "{4d36e968-e325-11ce-bfc1-08002be10318}";
    private const uint PresentOfClass = 0x100 | 0x200;
    private const string ObsOwn = "OBS Virtual Camera"; // what another OBS shows other programs: none runs beside the app's

    private static readonly Guid VideoInputs = new("860BB310-5D01-11D0-BD3B-00A0C911CE86");

    /// <summary>The microphones that are plugged in and on, after Windows' default.</summary>
    public static List<Microphone> Microphones()
    {
        using var devices = Registry.LocalMachine.OpenSubKey(Capture);
        var found = new List<Microphone> { Microphone.Default };
        foreach (var id in devices?.GetSubKeyNames() ?? [])
        {
            using var device = devices!.OpenSubKey(id);
            using var names = device?.OpenSubKey("Properties");
            if (device?.GetValue("DeviceState") is 1 && names?.GetValue(EndpointName) is string endpoint)
            {
                found.Add(new Microphone($"{endpoint} ({names.GetValue(DeviceName)})", $"{{0.0.1.00000000}}.{id}"));
            }
        }

        return found;
    }

    /// <summary>The cameras that are plugged in, as DirectShow lists them, and so OBS. Only their names are read: that opens none of them.</summary>
    public static List<Camera> Cameras()
    {
        var found = new List<Camera>();
        try
        {
            _ = ((ICreateDevEnum)new SystemDeviceEnum()).CreateClassEnumerator(VideoInputs, out var all, 0);
            for (var one = new IMoniker[1]; all?.Next(1, one, 0) == 0;) // null: there's none
            {
                var kind = typeof(IPropertyBag).GUID;
                one[0].BindToStorage(null!, null, ref kind, out var its);
                string Its(string what) => ((IPropertyBag)its).Read(what, out var value, 0) == 0 && value is string said ? said : "";
                if (Its("FriendlyName") is { Length: > 0 } name and not ObsOwn)
                {
                    found.Add(new Camera(name, $"{Window.Encoded(name)}:{Window.Encoded(Its("DevicePath"))}"));
                }
            }
        }
        catch (COMException)
        {
            // those that Windows couldn't say more of
        }

        return found;
    }

    /// <summary>The graphics cards in it now, as Windows numbers them: PCI\VEN_(who made it)&amp;DEV_...</summary>
    public static unsafe List<string> GraphicsCards()
    {
        if (CM_Get_Device_ID_List_SizeW(out var size, Displays, PresentOfClass) != 0 || size == 0)
        {
            return [];
        }

        var ids = new char[size];
        fixed (char* list = ids)
        {
            return CM_Get_Device_ID_ListW(Displays, list, size, PresentOfClass) == 0 ? [.. new string(ids).Split('\0', StringSplitOptions.RemoveEmptyEntries)] : [];
        }
    }

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_ID_List_SizeW(out uint size, string filter, uint flags);

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int CM_Get_Device_ID_ListW(string filter, char* list, uint size, uint flags);

    [ComImport]
    [Guid("62BE5D10-60EB-11D0-BD3B-00A0C911CE86")]
    private class SystemDeviceEnum;

    [ComImport]
    [Guid("29840822-5B84-11D0-BD3B-00A0C911CE86")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ICreateDevEnum
    {
        [PreserveSig]
        int CreateClassEnumerator(in Guid kind, out IEnumMoniker? all, int flags);
    }

    [ComImport]
    [Guid("55272A00-42CB-11CE-8135-00AA004BB851")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyBag
    {
        [PreserveSig]
        int Read([MarshalAs(UnmanagedType.LPWStr)] string name, [MarshalAs(UnmanagedType.Struct)] out object value, nint log);
    }
}
