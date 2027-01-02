using SolidBackup.Audio;
using SolidBackup.Audio.Devices;
using SolidBackup.Cli;
using SolidBackup.Configuration;
using SolidBackup.Tests.Audio.Devices;

using Spectre.Console.Testing;

using static SolidBackup.Tests.Cli.TestConsoles;

namespace SolidBackup.Tests.Cli;

public sealed class MainMenuTests : IDisposable
{
    private const string Input = SettingsMenu.InputChoice;
    private const string Output = SettingsMenu.OutputChoice;
    private const string Key = SettingPrompts.KeyChoice;
    private const string Style = SettingPrompts.StyleChoice;
    private const string Sound = SettingPrompts.SoundChoice;
    private const string Rhythm = SettingPrompts.RhythmChoice;
    private const string ChordChanges = SettingPrompts.ChordChangesChoice;
    private const string Features = SettingPrompts.FeaturesChoice;
    private const string Autoplay = SettingPrompts.AutoplayChoice;
    private const string Monitor = SettingsMenu.MonitorChoice;
    private const string Recording = SettingsMenu.RecordingChoice;

    // Where each item is in the main menu.
    private static readonly int Start = Item(MainMenu.StartChoice);
    private static readonly int Settings = Item(MainMenu.SettingsChoice);
    private static readonly int Quit = Item(MainMenu.QuitChoice);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "solid-backup-tests", Guid.NewGuid().ToString("N"));
    private readonly List<AppSettings> _started = [];

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Quit_ShowsTitleTableAndChoicesAndReturnsZero()
    {
        TestConsole console = Wide();
        Choose(console, Quit);

        int exitCode = Menu(console).Run();

        Assert.Equal(0, exitCode);
        Assert.Contains(MainMenu.Title, console.Output);
        Assert.Contains(MainMenu.StartChoice, console.Output);
        Assert.Contains(MainMenu.QuitChoice, console.Output);
        Assert.Contains("Kyrko", console.Output);
        Assert.Contains("Held, 90 BPM, 4/4", console.Output);
        Assert.Contains("2 per takt, känslighet medel", console.Output);
        Assert.Contains(console.Output.Split('\n'), line => line.Contains("Autospel") && line.Contains("av"));
        Assert.Contains("grind, ansättningar, ackordkaraktär, dynamik", console.Output);
        Assert.Empty(_started);
    }

    [Fact]
    public void StartIsPreselected_AndTheMenuComesBackAfterLiveMode()
    {
        TestConsole console = Wide();
        console.Input.PushKey(ConsoleKey.Enter);
        Choose(console, Quit);

        int exitCode = Menu(console).Run();

        Assert.Equal(0, exitCode);
        Assert.Equal(TestSettings.Default, Assert.Single(_started));
    }

    [Fact]
    public void TheMainMenu_HasOnlyTheActionsAndTheSettingsPage()
    {
        Assert.Equal(["Starta live", "Inspelningar", "Importera klipp", "Inställningar", "Avsluta"], MainMenu.Choices);
    }

    [Fact]
    public void EscInTheMainMenu_DoesNothing()
    {
        TestConsole console = Wide();
        console.Input.PushKey(ConsoleKey.Escape);
        Choose(console, Start);
        Choose(console, Quit);

        int exitCode = Menu(console).Run();

        Assert.Equal(0, exitCode);
        Assert.Single(_started);
    }

    [Fact]
    public void EveryChoice_ReachesLiveMode()
    {
        TestConsole console = Wide();
        ChangeEverything(console);
        Choose(console, Start);
        Choose(console, Quit);

        Menu(console).Run();

        AppSettings settings = Assert.Single(_started);
        Assert.Equal(Changed, settings);
        Assert.True(settings.RecordOn);
    }

    [Fact]
    public void TheChoices_AreRememberedByTheNextMenu()
    {
        TestConsole first = Wide();
        ChangeEverything(first);
        Choose(first, Quit);
        Menu(first).Run();

        // The next start shows the choices and preselects them: Enter on the style keeps Blues.
        TestConsole next = Wide();
        Open(next, Style);
        next.Input.PushKey(ConsoleKey.Enter);
        Leave(next);
        Choose(next, Start);
        Choose(next, Quit);
        Menu(next).Run();

        Assert.Contains("USB Audio", next.Output);
        Assert.Contains("D dorisk", next.Output);
        Assert.Contains("Blues", next.Output);
        Assert.Contains("Organ", next.Output);
        Assert.Contains("Strum, 120 BPM, 3/4", next.Output);
        Assert.Contains("varje slag, känslighet hög", next.Output);
        Assert.Contains(next.Output.Split('\n'), line => line.Contains("Autospel") && line.Contains("på"));
        Assert.Contains(next.Output.Split('\n'), line => line.Contains("Medhörning") && line.Contains("på, 35 %"));
        Assert.Contains("ansättningar, ackordkaraktär, dynamik", next.Output);
        Assert.Equal(Changed, Assert.Single(_started));
    }

    [Fact]
    public void ATempoOutOfRange_IsAskedAgainInSwedish()
    {
        TestConsole console = Wide();
        Open(console, Rhythm);
        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("300");
        console.Input.PushTextWithEnter("100");
        console.Input.PushKey(ConsoleKey.Enter);
        Leave(console);
        Choose(console, Start);
        Choose(console, Quit);

        Menu(console).Run();

        Assert.Contains(SettingPrompts.BpmRangeMessage, console.Output);
        Assert.Equal(100, Assert.Single(_started).Bpm);
    }

    [Fact]
    public void AMonitorLevelOutOfRange_IsAskedAgainInSwedish()
    {
        TestConsole console = Wide();
        Open(console, Monitor);
        console.Input.PushKey(ConsoleKey.UpArrow);
        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("150");
        console.Input.PushTextWithEnter("40");
        Leave(console);
        Choose(console, Start);
        Choose(console, Quit);

        Menu(console).Run();

        Assert.Contains(SettingPrompts.MonitorLevelMessage, console.Output);
        Assert.Equal((true, 40), (Assert.Single(_started).MonitorOn, _started[0].MonitorLevelPercent));
    }

    [Fact]
    public void MonitoringWithTheBuiltInSpeakers_IsNotedNextToTheSpeakerWarning()
    {
        TestConsole console = Wide();
        Open(console, Monitor);
        console.Input.PushKey(ConsoleKey.UpArrow);
        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("70");
        Leave(console);
        Choose(console, Quit);

        Menu(console, TestPreflight.Create(routes: new FakeRoutes(TestPreflight.Speakers))).Run();

        Assert.Contains(SettingTexts.MonitorOffUnsafeOutput, console.Output);
        Assert.Contains(console.Output.Split('\n'), line => line.Contains("Medhörning") && line.Contains("av (osäker utgång)"));
    }

    [Fact]
    public void MonitoringWithAnOutputWhoseRouteCannotBeRead_IsNotedAsOff()
    {
        TestConsole console = Wide();
        Open(console, Monitor);
        console.Input.PushKey(ConsoleKey.UpArrow);
        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("70");
        Leave(console);
        Choose(console, Quit);

        Menu(console, TestPreflight.Create(routes: new FakeRoutes((OutputRoute?)null))).Run();

        Assert.Contains(SettingTexts.MonitorOffUnsafeOutput, console.Output);
    }

    [Fact]
    public void AutoKey_AsksForNoMode()
    {
        TestConsole console = Wide();
        Open(console, Key);
        console.Input.PushKey(ConsoleKey.DownArrow);
        console.Input.PushKey(ConsoleKey.Enter);
        Choose(console); // Ionian
        Leave(console);
        Open(console, Key);
        console.Input.PushKey(ConsoleKey.UpArrow);
        console.Input.PushKey(ConsoleKey.Enter);
        Leave(console);
        Choose(console, Start);
        Choose(console, Quit);

        Menu(console).Run();

        // Had the mode been asked after auto, it would have taken the Enter meant for Start.
        Assert.Equal("auto", Assert.Single(_started).Key);
    }

    [Fact]
    public void NoFeatures_IsAChoice()
    {
        TestConsole console = Wide();
        Open(console, Features);
        foreach (int _ in Enumerable.Range(0, 4))
        {
            console.Input.PushKey(ConsoleKey.Spacebar);
            console.Input.PushKey(ConsoleKey.DownArrow);
        }

        console.Input.PushKey(ConsoleKey.Enter);
        Leave(console);
        Choose(console, Start);
        Choose(console, Quit);

        Menu(console).Run();

        AppSettings settings = Assert.Single(_started);
        Assert.False(settings.GateOn || settings.OnsetsOn || settings.ChordCharacterOn || settings.DynamicsOn);
        Assert.Contains("inga", console.Output);
    }

    [Fact]
    public void BuiltInSpeakers_AreWarnedAbout()
    {
        TestConsole console = Wide();
        Choose(console, Quit);
        Store().Save(TestSettings.Default with { OutputDevice = TestDevices.Speakers.Name });

        Menu(console, preflight: TestPreflight.Create(routes: new FakeRoutes(TestPreflight.Speakers))).Run();

        Assert.Contains(AudioPreflight.SpeakerWarning, console.Output);
    }

    [Fact]
    public void ASavedDeviceThatIsGone_IsShownAsMissing()
    {
        TestConsole console = Wide();
        Choose(console, Quit);
        Store().Save(TestSettings.Default with { InputDevice = "Gammal mikrofon" });

        Menu(console).Run();

        Assert.Contains("Gammal mikrofon (saknas)", console.Output);
    }

    [Fact]
    public void AChoiceThatCannotBeSaved_WarnsAndStillApplies()
    {
        // A file where the settings folder should be, so the folder cannot be created.
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "nested"), "");
        TestConsole console = Wide();
        Open(console, Sound);
        Choose(console, 2); // Pad, Organ, Pluck
        Leave(console);
        Choose(console, Start);
        Choose(console, Quit);

        Menu(console).Run();

        Assert.Contains("Valet kunde inte sparas", console.Output);
        Assert.Equal("Pluck", Assert.Single(_started).Sound);
    }

    [Fact]
    public void DevicesThatCannotBeListed_LeaveTheMenuWorking()
    {
        TestConsole console = Wide();
        Choose(console, Quit);

        int exitCode = new MainMenu(console, Store(), () => throw new AudioDeviceException("PortAudio kunde inte läsa enheterna."), TestPreflight.Create(), StartLive, NoRecordings, NoImport).Run();

        Assert.Equal(0, exitCode);
        Assert.Contains("Ljudfel: PortAudio kunde inte läsa enheterna.", console.Output);
    }

    [Fact]
    public void CtrlCInLiveMode_QuitsTheAppOnceLiveModeHasClosed()
    {
        TestConsole console = Wide();
        console.Input.PushKey(ConsoleKey.Enter);

        // Live mode returns once its audio is closed, saying Ctrl+C stopped it; no Avsluta is needed.
        int exitCode = new MainMenu(console, Store(), () => new FakeCatalog(), TestPreflight.Create(), _ => new LiveExit(0, Interrupted: true), NoRecordings, NoImport).Run();

        Assert.Equal(0, exitCode);
    }

    [Fact]
    public void ALiveModeError_ShowsTheMenuAgain()
    {
        TestConsole console = Wide();
        console.Input.PushKey(ConsoleKey.Enter);
        Choose(console, Quit);
        int runs = 0;

        // Live mode has shown its Swedish error (e.g. a device that cannot be opened) and returns 1.
        int exitCode = new MainMenu(console, Store(), () => new FakeCatalog(), TestPreflight.Create(), _ =>
        {
            runs++;
            return new LiveExit(1, Interrupted: false);
        }, NoRecordings, NoImport).Run();

        Assert.Equal(0, exitCode);
        Assert.Equal(1, runs);
        Assert.Equal(2, console.Output.Split("│ Ingång").Length - 1);
    }

    [Fact]
    public void CtrlCInLiveMode_KeepsLiveModesExitCode()
    {
        TestConsole console = Wide();
        console.Input.PushKey(ConsoleKey.Enter);

        // A recording that could not be saved is not reported as success.
        int exitCode = new MainMenu(console, Store(), () => new FakeCatalog(), TestPreflight.Create(), _ => new LiveExit(1, Interrupted: true), NoRecordings, NoImport).Run();

        Assert.Equal(1, exitCode);
    }

    [Fact]
    public void ADefaultOutputThatBecameTheSpeakersDuringLiveMode_IsWarnedAboutAfterwards()
    {
        TestConsole console = Wide();
        console.Input.PushKey(ConsoleKey.Enter);
        Choose(console, Quit);
        AudioDeviceInfo speakersAsDefault = TestDevices.Speakers with { IsDefaultOutput = true };
        AudioDeviceInfo[] devices = [TestDevices.Microphone, TestDevices.Headphones];
        AudioPreflight preflight = TestPreflight.Create(
            routes: new FakeRoutes(name => name == TestDevices.Speakers.Name ? TestPreflight.Speakers : TestPreflight.HeadphoneJack));

        new MainMenu(console, Store(), () => new FakeCatalog(devices), preflight, _ =>
        {
            // The headphones are unplugged while playing.
            devices = [TestDevices.Microphone, speakersAsDefault];
            return new LiveExit(0, Interrupted: false);
        }, NoRecordings, NoImport).Run();

        // Not before live mode, with the headphones; once after it.
        Assert.Single(console.Output.Split(AudioPreflight.SpeakerWarning).Skip(1));
    }

    [Fact]
    public void ASavedDeviceNameInAnotherCase_StartsOnItsDevice()
    {
        TestConsole console = Wide();
        Store().Save(TestSettings.Default with { InputDevice = "usb audio" });
        Open(console, Input);
        Choose(console);
        Leave(console);
        Choose(console, Start);
        Choose(console, Quit);

        Menu(console).Run();

        Assert.Equal(TestDevices.UsbInterface.Name, Assert.Single(_started).InputDevice);
        Assert.DoesNotContain("(saknas)", console.Output);
    }

    [Fact]
    public void NonInteractiveTerminal_ShowsSwedishMessageAndReturnsOne()
    {
        TestConsole console = new();

        int exitCode = Menu(console).Run();

        Assert.Equal(1, exitCode);
        Assert.Contains(MainMenu.NotInteractiveMessage, console.Output);
    }

    private static AppSettings Changed => TestSettings.Default with
    {
        InputDevice = TestDevices.UsbInterface.Name,
        OutputDevice = TestDevices.Headphones.Name,
        Key = "D",
        Mode = "Dorian",
        HarmonyStyle = "Blues",
        Sound = "Organ",
        RhythmPattern = "Strum",
        Bpm = 120,
        TimeSignature = "3/4",
        ChordChangesPerBar = "Beat",
        ChordChangeSensitivity = "High",
        GateOn = false,
        Autoplay = true,
        MonitorOn = true,
        MonitorLevelPercent = 35,
        RecordOn = true,
    };

    // Each prompt starts on the current value, so every step moves from the defaults.
    private static void ChangeEverything(TestConsole console)
    {
        Open(console, Input);
        Choose(console, 2); // "", Microphone, USB Audio
        Leave(console);
        Open(console, Output);
        Choose(console, 2); // "", USB Audio, Externa hörlurar, Högtalare
        Leave(console);
        Open(console, Key);
        Choose(console, 3); // auto, C, Db, D
        Choose(console, 1); // Ionian, Dorian
        Leave(console);
        Open(console, Style);
        Choose(console, 5); // Church, Campfire, Drone, Pop, Modal, Blues
        Leave(console);
        Open(console, Sound);
        Choose(console, 1); // Pad, Organ
        Leave(console);
        Open(console, Rhythm);
        Choose(console, 2); // Held, Arpeggio, Strum
        console.Input.PushTextWithEnter("120");
        Choose(console, 1); // 4/4, 3/4
        Leave(console);
        Open(console, ChordChanges);
        Choose(console, 1); // Off, 1, 2, Beat
        Choose(console, 1); // Low, Medium, High
        Leave(console);
        Open(console, Features);
        console.Input.PushKey(ConsoleKey.Spacebar); // gate off
        console.Input.PushKey(ConsoleKey.Enter);
        Leave(console);
        Open(console, Autoplay);
        console.Input.PushKey(ConsoleKey.UpArrow); // på, [av]
        console.Input.PushKey(ConsoleKey.Enter);
        Leave(console);
        Open(console, Monitor);
        console.Input.PushKey(ConsoleKey.UpArrow); // på, [av]
        console.Input.PushKey(ConsoleKey.Enter);
        console.Input.PushTextWithEnter("35");
        Leave(console);
        Open(console, Recording);
        console.Input.PushKey(ConsoleKey.UpArrow); // på, [av]
        console.Input.PushKey(ConsoleKey.Enter);
        Leave(console);
    }

    // From the main menu to a setting's question: Inställningar, its submenu, the setting.
    private static void Open(TestConsole console, string setting)
    {
        int group = SettingsMenu.Groups.ToList().FindIndex(group => group.Settings.Contains(setting));
        Choose(console, Settings);
        Choose(console, group);
        Choose(console, SettingsMenu.Groups[group].Settings.ToList().IndexOf(setting));
    }

    private SettingsStore Store()
    {
        return new SettingsStore(SettingsStore.BundledDefaultsPath, Path.Combine(_folder, "nested", "usersettings.json"));
    }

    private MainMenu Menu(TestConsole console, AudioPreflight? preflight = null)
    {
        return new MainMenu(console, Store(), () => new FakeCatalog(), preflight ?? TestPreflight.Create(), StartLive, NoRecordings, NoImport);
    }

    // No test here imports a clip.
    private static void NoImport(AppSettings settings)
    {
        throw new InvalidOperationException("Importera klipp is not opened.");
    }

    // No test here opens Inspelningar.
    private static void NoRecordings(AppSettings settings)
    {
        throw new InvalidOperationException("Inspelningar is not opened.");
    }

    private static int Item(string choice)
    {
        return MainMenu.Choices.ToList().IndexOf(choice);
    }

    private LiveExit StartLive(AppSettings settings)
    {
        _started.Add(settings);
        return new LiveExit(0, Interrupted: false);
    }
}
