using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using SolidBackup.Audio.Devices;

namespace SolidBackup.Audio.Windows;

/// <summary>
/// Reads what an output device is from Windows's Core Audio (MMDevice), finding it by the same name PortAudio reports
/// for WASAPI. The devices are read anew on every call, so headphones plugged in or out since the last call are seen
/// (monitoring depends on it).
/// </summary>
public sealed class WindowsRouteSource : IOutputRouteSource
{
    private const int RenderFlow = 0;
    private const int ActiveState = 1;
    private const int ReadAccess = 0;
    private const ushort TextType = 31;
    private const ushort NumberType = 19;

    private static readonly Guid DeviceProperties = new("a45c254e-df1c-4efd-8020-67d146a850e0");
    private static readonly PropertyKey FriendlyName = new(DeviceProperties, 14);
    private static readonly PropertyKey EnumeratorName = new(DeviceProperties, 24);
    private static readonly PropertyKey FormFactor = new(new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"), 0);

    public OutputRoute? Route(string deviceName)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        try
        {
            return WindowsEndpoint.Route(Find(deviceName));
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // Every active output with the name, as two can share one. A call that fails, e.g. as the device is pulled out
    // meanwhile, leaves what it asked about unread.
    [SupportedOSPlatform("windows")]
    private static List<WindowsEndpoint> Find(string deviceName)
    {
        List<WindowsEndpoint> endpoints = [];

        // The COM objects are released at once rather than by the collector: monitoring calls this twice a second.
        IDeviceEnumerator enumerator = (IDeviceEnumerator)new DeviceEnumerator();
        IDeviceCollection? devices = null;
        try
        {
            if (Failed(enumerator.EnumAudioEndpoints(RenderFlow, ActiveState, out devices)) || Failed(devices.GetCount(out uint count)))
            {
                return endpoints;
            }

            for (uint index = 0; index < count; index++)
            {
                if (Read(devices, index, deviceName) is { } endpoint)
                {
                    endpoints.Add(endpoint);
                }
            }

            return endpoints;
        }
        finally
        {
            Release(devices);
            Release(enumerator);
        }
    }

    // The device at the index, or null when it has another name.
    [SupportedOSPlatform("windows")]
    private static WindowsEndpoint? Read(IDeviceCollection devices, uint index, string deviceName)
    {
        IDevice? device = null;
        IPropertyStore? properties = null;
        try
        {
            if (Failed(devices.Item(index, out device))
                || Failed(device.OpenPropertyStore(ReadAccess, out properties))
                || Text(properties, FriendlyName) != deviceName)
            {
                return null;
            }

            return Text(properties, EnumeratorName) is { } bus && Number(properties, FormFactor) is { } form
                ? new WindowsEndpoint((EndpointForm)form, bus)
                : WindowsEndpoint.Unread;
        }
        finally
        {
            Release(properties);
            Release(device);
        }
    }

    private static bool Failed(int result)
    {
        return result < 0;
    }

    private static string? Text(IPropertyStore properties, PropertyKey key)
    {
        if (Failed(properties.GetValue(ref key, out PropertyValue value)))
        {
            return null;
        }

        try
        {
            return value.Type == TextType ? Marshal.PtrToStringUni(value.Pointer) : null;
        }
        finally
        {
            _ = PropVariantClear(ref value);
        }
    }

    private static int? Number(IPropertyStore properties, PropertyKey key)
    {
        return !Failed(properties.GetValue(ref key, out PropertyValue value)) && value.Type == NumberType ? value.Number : null;
    }

    [SupportedOSPlatform("windows")]
    private static void Release(object? comObject)
    {
        if (comObject is not null)
        {
            Marshal.ReleaseComObject(comObject);
        }
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropertyValue value);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct PropertyKey(Guid Group, uint Id);

    // PROPVARIANT: a type, and a value that is a pointer or a number.
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropertyValue
    {
        [FieldOffset(0)]
        public ushort Type;

        [FieldOffset(8)]
        public IntPtr Pointer;

        [FieldOffset(8)]
        public int Number;
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class DeviceEnumerator;

    // The COM interfaces declare their methods in the order of their tables, up to the last one used. They return
    // their result codes, as .NET would otherwise turn some of them into exceptions of many kinds.
    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IDeviceCollection devices);
    }

    [ComImport]
    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDeviceCollection
    {
        [PreserveSig]
        int GetCount(out uint count);

        [PreserveSig]
        int Item(uint index, out IDevice device);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        [PreserveSig]
        int Activate(ref Guid interfaceId, int context, IntPtr parameters, out IntPtr activated);

        [PreserveSig]
        int OpenPropertyStore(int access, out IPropertyStore properties);
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig]
        int GetCount(out uint count);

        [PreserveSig]
        int GetAt(uint index, out PropertyKey key);

        [PreserveSig]
        int GetValue(ref PropertyKey key, out PropertyValue value);
    }
}
