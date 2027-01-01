using System.Security;

using Microsoft.Win32;

using SolidBackup.Audio.Devices;

namespace SolidBackup.Audio.Windows;

/// <summary>
/// Reads Windows's microphone access from the registry, where its privacy settings keep it: one value for the computer,
/// one for the user's apps and one for the user's desktop apps, such as this one.
/// </summary>
public sealed class WindowsPermissionSource : IMicrophonePermissionSource
{
    private const string ConsentKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";
    private const string DesktopAppsKey = ConsentKey + @"\NonPackaged";
    private const string ValueName = "Value";
    private const string Allow = "Allow";
    private const string Deny = "Deny";

    public MicrophonePermission Status()
    {
        if (!OperatingSystem.IsWindows())
        {
            return MicrophonePermission.Unknown;
        }

        try
        {
            using RegistryKey? computer = Registry.LocalMachine.OpenSubKey(ConsentKey);
            using RegistryKey? apps = Registry.CurrentUser.OpenSubKey(ConsentKey);
            using RegistryKey? desktopApps = Registry.CurrentUser.OpenSubKey(DesktopAppsKey);
            return From(computer?.GetValue(ValueName) as string, apps?.GetValue(ValueName) as string, desktopApps?.GetValue(ValueName) as string);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return MicrophonePermission.Unknown;
        }
    }

    /// <summary>The access the three values give together; null is a value that is not there.</summary>
    public static MicrophonePermission From(string? computer, string? apps, string? desktopApps)
    {
        string?[] switches = [computer, apps, desktopApps];
        if (switches.Contains(Deny))
        {
            return MicrophonePermission.Denied;
        }

        return switches.All(value => value == Allow) ? MicrophonePermission.Authorized : MicrophonePermission.Unknown;
    }
}
