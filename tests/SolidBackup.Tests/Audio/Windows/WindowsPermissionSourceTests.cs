using SolidBackup.Audio.Devices;
using SolidBackup.Audio.Windows;

namespace SolidBackup.Tests.Audio.Windows;

public class WindowsPermissionSourceTests
{
    [Fact]
    public void EveryCombinationOfTheSwitches_BlocksWhenAnyIsOff_AndNeedsAllToBeAllowed()
    {
        string?[] values = ["Allow", "Deny", null, "Prompt"];
        foreach (string? computer in values)
        {
            foreach (string? apps in values)
            {
                foreach (string? desktopApps in values)
                {
                    string?[] switches = [computer, apps, desktopApps];
                    MicrophonePermission expected = switches.Contains("Deny") ? MicrophonePermission.Denied
                        : switches.All(value => value == "Allow") ? MicrophonePermission.Authorized
                        : MicrophonePermission.Unknown;

                    Assert.Equal(expected, WindowsPermissionSource.From(computer, apps, desktopApps));
                }
            }
        }
    }

    [Fact]
    public void Status_CanBeReadOnAnySystem()
    {
        Assert.True(Enum.IsDefined(new WindowsPermissionSource().Status()));
    }
}
