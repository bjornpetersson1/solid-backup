using SolidBackup.Audio;
using SolidBackup.Audio.Devices;
using SolidBackup.Configuration;

using Spectre.Console;

namespace SolidBackup.Cli;

/// <summary>
/// The start menu: a table of the current choices, live mode, the recordings, importing a clip, the settings page
/// (<see cref="SettingsMenu"/>, which saves each choice at once) and quit. Live mode runs through
/// <paramref name="startLive"/> (<see cref="LiveCommand.Play"/>, recording when <c>RecordOn</c> is on) and comes back to the menu after q or Esc; Ctrl+C
/// quits the app, from live mode once its audio and recording have closed.
/// </summary>
public sealed class MainMenu(
    IAnsiConsole console,
    SettingsStore store,
    Func<IAudioDeviceCatalog> openCatalog,
    AudioPreflight preflight,
    Func<AppSettings, LiveExit> startLive,
    Action<AppSettings> openRecordings,
    Action<AppSettings> openImport)
{
    public const string Title = "solid-backup";
    public const string StartChoice = "Starta live";
    public const string SettingsChoice = "Inställningar";
    public const string QuitChoice = "Avsluta";
    public const string NotInteractiveMessage = "Menyn kräver en interaktiv terminal.";

    private const string RecordingsChoice = "Inspelningar";
    private const string ImportChoice = "Importera klipp";

    private readonly MenuDevices _devices = new(console, openCatalog, preflight);

    /// <summary>The menu's items, in the order shown; the first is preselected.</summary>
    public static IReadOnlyList<string> Choices { get; } = [StartChoice, RecordingsChoice, ImportChoice, SettingsChoice, QuitChoice];

    /// <summary>Shows the menu until Avsluta or Ctrl+C.</summary>
    public int Run()
    {
        console.Write(new Rule($"[bold]{Title}[/]"));
        if (!console.Profile.Capabilities.Interactive)
        {
            console.MarkupLine($"[red]{NotInteractiveMessage}[/]");
            return 1;
        }

        SettingsLoadResult loaded = store.Load();
        ConsoleMessages.SettingsMessage(console, loaded);
        AppSettings settings = loaded.Settings;
        _devices.Read(settings);
        SettingsMenu settingsMenu = new(console, store, _devices);
        Console.CancelKeyPress += QuitOnCtrlC;
        try
        {
            while (true)
            {
                settingsMenu.ShowTable(SettingsMenu.AllSettings, settings);
                _devices.ShowWarnings(settings);
                switch (console.Prompt(new SelectionPrompt<string>().Title("Vad vill du göra?").AddChoices(Choices)))
                {
                    case StartChoice:
                        LiveExit? exit = null;
                        WithoutQuitOnCtrlC(() => exit = startLive(settings));
                        if (exit is { Interrupted: true } interrupted)
                        {
                            return interrupted.ExitCode;
                        }

                        _devices.Read(settings);
                        break;
                    case RecordingsChoice:
                        openRecordings(settings);
                        break;
                    case ImportChoice:
                        WithoutQuitOnCtrlC(() => openImport(settings));
                        break;
                    case SettingsChoice:
                        settings = settingsMenu.Run(settings);
                        break;
                    default:
                        return 0;
                }
            }
        }
        finally
        {
            Console.CancelKeyPress -= QuitOnCtrlC;
        }
    }

    // In the menu's prompts nothing is open and every choice is already saved, so Ctrl+C ends the app at once.
    private void QuitOnCtrlC(object? sender, ConsoleCancelEventArgs args)
    {
        args.Cancel = true;
        console.Cursor.Show();
        Environment.Exit(0);
    }

    // Live mode and the import handle Ctrl+C themselves, so the audio, a recording, a conversion or a half-written result
    // is closed or cleaned up; the menu stops listening while they run.
    private void WithoutQuitOnCtrlC(Action run)
    {
        Console.CancelKeyPress -= QuitOnCtrlC;
        try
        {
            run();
        }
        finally
        {
            Console.CancelKeyPress += QuitOnCtrlC;
        }
    }
}
