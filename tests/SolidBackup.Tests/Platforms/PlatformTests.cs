using SolidBackup.Audio.Devices;
using SolidBackup.Audio.MacOS;
using SolidBackup.Audio.PortAudio;
using SolidBackup.Audio.Windows;
using SolidBackup.Import;
using SolidBackup.Platforms;

namespace SolidBackup.Tests.Platforms;

/// <summary>E10-1: the parts that depend on the operating system, asked for on any machine.</summary>
public class PlatformTests
{
    [Fact]
    public void MacOS_GetsItsParts()
    {
        Platform platform = Platform.For(PlatformKind.MacOS);

        Assert.True(platform.IsSupported);
        Assert.Equal(AudioHost.CoreAudio, platform.AudioHost);
        Assert.IsType<CoreAudioRouteSource>(platform.Routes);
        Assert.IsType<AvFoundationPermissionSource>(platform.Permission);
        Assert.Contains("Systeminställningar", platform.MicrophoneTexts.Blocked);
        Assert.Equal(
            Path.Combine(Folder(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "solid-backup", "usersettings.json"),
            platform.UserSettingsPath);
        Assert.IsType<AfconvertConverter>(platform.Converter);
        Assert.Equal("a b", platform.ParseClipPath(@"a\ b"));
    }

    [Fact]
    public void Windows_GetsItsParts()
    {
        Platform platform = Platform.For(PlatformKind.Windows);

        Assert.True(platform.IsSupported);
        Assert.Equal(AudioHost.Wasapi, platform.AudioHost);
        Assert.IsType<WindowsRouteSource>(platform.Routes);
        Assert.IsType<WindowsPermissionSource>(platform.Permission);
        Assert.Equal(MicrophoneTexts.Windows, platform.MicrophoneTexts);
        Assert.Equal(
            Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), "solid-backup", "usersettings.json"),
            platform.UserSettingsPath);
        Assert.IsType<MediaFoundationConverter>(platform.Converter);
        Assert.Equal(@"C:\a b", platform.ParseClipPath(@"C:\a b"));
    }

    [Fact]
    public void AnotherSystem_IsNotSupported()
    {
        Assert.False(Platform.For(PlatformKind.Other).IsSupported);
    }

    [Fact]
    public void Current_IsTheSystemTheTestsRunOn()
    {
        Assert.Equal(OperatingSystem.IsWindows(), Platform.Current.Kind == PlatformKind.Windows);
        Assert.Equal(OperatingSystem.IsMacOS(), Platform.Current.Kind == PlatformKind.MacOS);
    }

    private static string Folder(Environment.SpecialFolder folder)
    {
        return Environment.GetFolderPath(folder);
    }
}
