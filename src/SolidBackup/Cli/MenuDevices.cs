using SolidBackup.Audio;
using SolidBackup.Audio.Devices;
using SolidBackup.Configuration;
using SolidBackup.Live;

using Spectre.Console;

namespace SolidBackup.Cli;

/// <summary>
/// The devices as the menu's pages know them: the list from the last <see cref="Read"/>, whether the chosen output is
/// safe for monitoring, and the warnings about it (E2-3, E7-3).
/// </summary>
public sealed class MenuDevices(IAnsiConsole console, Func<IAudioDeviceCatalog> openCatalog, AudioPreflight preflight)
{
    private const string SystemDefault = "Systemets standard";

    private IReadOnlyList<AudioDeviceInfo> _devices = [];
    private string? _speakerWarning;
    private bool _outputSafe;

    /// <summary>
    /// Lists the devices again: when the menu starts, before a device choice and after live mode, so a device plugged in
    /// meanwhile appears and the speaker check follows a default output that changed.
    /// </summary>
    public void Read(AppSettings settings)
    {
        try
        {
            using IAudioDeviceCatalog catalog = openCatalog();
            _devices = catalog.Devices;
        }
        catch (AudioDeviceException exception)
        {
            ConsoleMessages.AudioError(console, exception);
            _devices = [];
        }

        CheckSpeakers(settings);
    }

    public void CheckSpeakers(AppSettings settings)
    {
        AudioDeviceInfo? output = DeviceSelector.Find(_devices, settings.OutputDevice, AudioDirection.Output);
        OutputCheck check = output is null ? default : preflight.CheckOutput(output.Name);
        _speakerWarning = check.SpeakerWarning;
        _outputSafe = check.SafeForMonitoring;
    }

    /// <summary>Whether live mode would monitor with these settings: it is on and the output is safe for it.</summary>
    public bool Monitors(AppSettings settings)
    {
        return InputMonitor.Monitors(settings, _outputSafe);
    }

    /// <summary>The speaker warning, and a note when monitoring is on but the output is not safe for it.</summary>
    public void ShowWarnings(AppSettings settings)
    {
        if (_speakerWarning is { } warning)
        {
            ConsoleMessages.Warning(console, warning);
        }

        if (settings.MonitorOn && !Monitors(settings))
        {
            ConsoleMessages.Warning(console, SettingTexts.MonitorOffUnsafeOutput);
        }
    }

    /// <summary>A saved name, or the system default for an empty one, marked when no such device is there.</summary>
    public string Text(string name, AudioDirection direction)
    {
        string shown = name.Length == 0 ? SystemDefault : name;
        return DeviceSelector.Find(_devices, name, direction) is null ? $"{shown} (saknas)" : shown;
    }

    /// <summary>Asks for a device; the answer is its name, or empty for the system default.</summary>
    public string Ask(AudioDirection direction, string current)
    {
        // Names are matched as the devices are chosen (ignoring case and Unicode form), so a saved name starts on its
        // device's row; a saved device that is gone gets a row of its own.
        AudioDeviceInfo? saved = current.Length == 0 ? null : DeviceSelector.Find(_devices, current, direction);
        List<string> names = [string.Empty, .. _devices.Where(device => device.Supports(direction)).Select(device => device.Name)];
        if (current.Length > 0 && saved is null)
        {
            names.Add(current);
        }

        AudioDeviceInfo? systemDefault = DeviceSelector.Find(_devices, string.Empty, direction);
        return console.Prompt(new SelectionPrompt<string>()
            .Title(direction == AudioDirection.Input ? "Vilken ingång?" : "Vilken utgång?")
            .AddChoices(names)
            .DefaultValue(saved?.Name ?? current)
            .UseConverter(name => Markup.Escape(
                name.Length > 0 && name == systemDefault?.Name ? $"{name} {DeviceListCommand.DefaultTag}" : Text(name, direction))));
    }
}
