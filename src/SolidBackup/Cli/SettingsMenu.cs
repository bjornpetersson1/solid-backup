using SolidBackup.Audio.Devices;
using SolidBackup.Configuration;

using Spectre.Console;

namespace SolidBackup.Cli;

/// <summary>A submenu of the settings page: its name and its settings, in the order shown.</summary>
public sealed record SettingsGroup(string Name, IReadOnlyList<string> Settings);

/// <summary>
/// The menu's Inställningar (E9-1): a page with one submenu per group of settings. Each choice is saved to the user
/// settings file as soon as it is made, so it is the next start's default. Esc and Tillbaka lead to the page above.
/// </summary>
public sealed class SettingsMenu(IAnsiConsole console, SettingsStore store, MenuDevices devices)
{
    public const string BackChoice = RecordingsMenu.BackChoice;
    public const string InputChoice = "Ingång";
    public const string OutputChoice = "Utgång";
    public const string MonitorChoice = "Medhörning";
    public const string RecordingChoice = "Inspelning";

    private static readonly SettingsGroup InOut = new("In och ut", [InputChoice, OutputChoice, MonitorChoice, RecordingChoice]);

    private readonly SettingPrompts _prompts = new(console);

    /// <summary>The settings page's submenus, in the order shown.</summary>
    public static IReadOnlyList<SettingsGroup> Groups { get; } =
    [
        InOut,
        new("Musik", [SettingPrompts.KeyChoice, SettingPrompts.StyleChoice, SettingPrompts.ChordChangesChoice, SettingPrompts.AutoplayChoice]),
        new("Klang och rytm", [SettingPrompts.SoundChoice, SettingPrompts.RhythmChoice, SettingPrompts.FeaturesChoice]),
    ];

    /// <summary>Every setting, in the order of the main menu's table.</summary>
    public static IReadOnlyList<string> AllSettings { get; } =
        [InputChoice, OutputChoice, .. SettingPrompts.MusicChoices, MonitorChoice, RecordingChoice];

    /// <summary>Shows the settings page until Esc or Tillbaka, and gives back the settings as they then are.</summary>
    public AppSettings Run(AppSettings settings)
    {
        while (true)
        {
            string choice = AskPage("Vilka inställningar?", Groups.Select(group => group.Name));
            if (choice == BackChoice)
            {
                return settings;
            }

            settings = RunGroup(Groups.Single(group => group.Name == choice), settings);
        }
    }

    /// <summary>A table of these settings and their current values.</summary>
    public void ShowTable(IEnumerable<string> names, AppSettings settings)
    {
        Table table = new Table().AddColumn("Inställning").AddColumn("Val");
        foreach (string name in names)
        {
            table.AddRow(name, Markup.Escape(Text(name, settings)));
        }

        console.Write(table);
    }

    private AppSettings RunGroup(SettingsGroup group, AppSettings settings)
    {
        while (true)
        {
            ShowTable(group.Settings, settings);
            if (group == InOut)
            {
                devices.ShowWarnings(settings);
            }

            string choice = AskPage($"{group.Name}: vad vill du ändra?", group.Settings);
            if (choice == BackChoice)
            {
                return settings;
            }

            if (choice is InputChoice or OutputChoice)
            {
                devices.Read(settings);
            }

            AppSettings changed = Change(choice, settings);
            if (changed != settings)
            {
                settings = changed;
                Save(settings);
                devices.CheckSpeakers(settings);
            }
        }
    }

    // A page's items and Tillbaka, which Esc chooses too.
    private string AskPage(string title, IEnumerable<string> items)
    {
        return console.Prompt(new SelectionPrompt<string>().Title(title).AddChoices([.. items, BackChoice]).AddCancelResult(BackChoice));
    }

    private string Text(string name, AppSettings settings)
    {
        return name switch
        {
            InputChoice => devices.Text(settings.InputDevice, AudioDirection.Input),
            OutputChoice => devices.Text(settings.OutputDevice, AudioDirection.Output),
            MonitorChoice => SettingTexts.Monitor(settings, devices.Monitors(settings)),
            RecordingChoice => SettingTexts.OnOff(settings.RecordOn),
            _ => SettingPrompts.MusicText(name, settings),
        };
    }

    private AppSettings Change(string choice, AppSettings settings)
    {
        return choice switch
        {
            InputChoice => settings with { InputDevice = devices.Ask(AudioDirection.Input, settings.InputDevice) },
            OutputChoice => settings with { OutputDevice = devices.Ask(AudioDirection.Output, settings.OutputDevice) },
            MonitorChoice => _prompts.Monitor(settings),
            RecordingChoice => _prompts.Recording(settings),
            _ => _prompts.ChangeMusic(choice, settings),
        };
    }

    private void Save(AppSettings settings)
    {
        try
        {
            store.Save(settings);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ConsoleMessages.Warning(console, $"Valet kunde inte sparas ({exception.Message}); det gäller ändå den här gången.");
        }
    }
}
