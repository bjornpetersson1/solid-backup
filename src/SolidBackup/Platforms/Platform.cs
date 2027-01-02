using SolidBackup.Audio.Devices;
using SolidBackup.Audio.MacOS;
using SolidBackup.Audio.PortAudio;
using SolidBackup.Audio.Windows;
using SolidBackup.Import;

namespace SolidBackup.Platforms;

public enum PlatformKind
{
    MacOS,
    Windows,

    /// <summary>Not supported: only the commands that read and write files run there.</summary>
    Other,
}

/// <summary>The parts of the app that depend on the operating system, all chosen here (E10-1).</summary>
public sealed record Platform(
    PlatformKind Kind,
    AudioHost AudioHost,
    IOutputRouteSource Routes,
    IMicrophonePermissionSource Permission,
    MicrophoneTexts MicrophoneTexts,
    string UserSettingsPath,
    IAudioConverter Converter,
    Func<string, string> ParseClipPath)
{
    public const string UnsupportedMessage = "solid-backup stöder bara macOS och Windows.";

    public static Platform Current { get; } = For(CurrentKind());

    public bool IsSupported => Kind != PlatformKind.Other;

    public static Platform For(PlatformKind kind)
    {
        // A system that is not supported never gets as far as the audio parts; macOS's leave them unread there.
        return kind == PlatformKind.Windows ? Windows() : MacOS() with { Kind = kind };
    }

    private static PlatformKind CurrentKind()
    {
        if (OperatingSystem.IsWindows())
        {
            return PlatformKind.Windows;
        }

        return OperatingSystem.IsMacOS() ? PlatformKind.MacOS : PlatformKind.Other;
    }

    private static Platform MacOS()
    {
        string terminalName = MicrophoneTexts.TerminalName(Environment.GetEnvironmentVariable("TERM_PROGRAM"));
        return new Platform(
            PlatformKind.MacOS,
            AudioHost.CoreAudio,
            new CoreAudioRouteSource(),
            new AvFoundationPermissionSource(),
            MicrophoneTexts.ForMacOS(terminalName),
            SettingsPath(Environment.SpecialFolder.UserProfile, "Library", "Application Support"),
            new AfconvertConverter(),
            ClipPath.Parse);
    }

    private static Platform Windows()
    {
        return new Platform(
            PlatformKind.Windows,
            AudioHost.Wasapi,
            new WindowsRouteSource(),
            new WindowsPermissionSource(),
            MicrophoneTexts.Windows,
            SettingsPath(Environment.SpecialFolder.ApplicationData),
            new MediaFoundationConverter(),
            ClipPath.ParseWindows);
    }

    private static string SettingsPath(Environment.SpecialFolder root, params string[] folders)
    {
        return Path.Combine([Environment.GetFolderPath(root), .. folders, "solid-backup", "usersettings.json"]);
    }
}
