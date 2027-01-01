using SolidBackup.Audio;
using SolidBackup.Audio.Devices;
using SolidBackup.Cli;
using SolidBackup.Configuration;
using SolidBackup.Tests.Audio.Devices;

using Spectre.Console.Testing;

using static SolidBackup.Tests.Cli.TestConsoles;

namespace SolidBackup.Tests.Cli;

/// <summary>E9-1: the settings page, its submenus and the way back from them. Changing each setting is in <see cref="MainMenuTests"/>.</summary>
public sealed class SettingsMenuTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "solid-backup-tests", Guid.NewGuid().ToString("N"));

    public static TheoryData<int, bool> PagesAndWaysBack
    {
        get
        {
            TheoryData<int, bool> data = [];
            foreach (int group in Enumerable.Range(0, SettingsMenu.Groups.Count))
            {
                data.Add(group, true);
                data.Add(group, false);
            }

            return data;
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void TheGroups_HoldEverySettingOnce()
    {
        Assert.Equal(["In och ut", "Musik", "Klang och rytm"], SettingsMenu.Groups.Select(group => group.Name));
        Assert.Equal(["Ingång", "Utgång", "Medhörning", "Inspelning"], SettingsMenu.Groups[0].Settings);
        Assert.Equal(["Tonart", "Stil", "Ackordbyten", "Autospel"], SettingsMenu.Groups[1].Settings);
        Assert.Equal(["Ljud", "Rytm", "Nivåfunktioner"], SettingsMenu.Groups[2].Settings);
        Assert.Equal(11, SettingsMenu.AllSettings.Count);
        Assert.Equal(SettingsMenu.AllSettings.Order(), SettingsMenu.Groups.SelectMany(group => group.Settings).Order());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheSettingsPage_IsLeftWithEscAndWithTillbaka(bool esc)
    {
        TestConsole console = Wide();
        GoBack(console, esc, SettingsMenu.Groups.Count);

        // Any further question would fail for want of input.
        AppSettings settings = Run(console, TestSettings.Default);

        Assert.Equal(TestSettings.Default, settings);
        Assert.False(console.Input.IsKeyAvailable());
    }

    [Theory]
    [MemberData(nameof(PagesAndWaysBack))]
    public void ASubmenu_LeadsBackToTheSettingsPage_WithEscAndWithTillbaka(int group, bool esc)
    {
        TestConsole console = Wide();
        Choose(console, group);
        GoBack(console, esc, SettingsMenu.Groups[group].Settings.Count);

        // Back on the settings page, another submenu can be opened.
        int next = (group + 1) % SettingsMenu.Groups.Count;
        Choose(console, next);
        Leave(console);

        AppSettings settings = Run(console, TestSettings.Default);

        Assert.Equal(TestSettings.Default, settings);
        Assert.False(console.Input.IsKeyAvailable());
        Assert.Equal(1, Count(console, $"│ {SettingsMenu.Groups[group].Settings[0]} "));
        Assert.Equal(1, Count(console, $"│ {SettingsMenu.Groups[next].Settings[0]} "));
    }

    [Fact]
    public void ASubmenu_ShowsOnlyItsOwnRows_AndComesBackWithTheNewValueSaved()
    {
        TestConsole console = Wide();
        Choose(console, 2);
        Choose(console);
        Choose(console, 1); // Pad, Organ
        Leave(console);

        AppSettings settings = Run(console, TestSettings.Default);

        Assert.Equal("Organ", settings.Sound);
        Assert.Equal("Organ", Store().Load().Settings.Sound);
        Assert.Contains(console.Output.Split('\n'), line => line.Contains("│ Ljud") && line.Contains("Pad"));
        Assert.Contains(console.Output.Split('\n'), line => line.Contains("│ Ljud") && line.Contains("Organ"));
        Assert.DoesNotContain("│ Tonart", console.Output);
        Assert.DoesNotContain("│ Ingång", console.Output);
    }

    [Fact]
    public void TheWarnings_AreShownInInOchUt_AndNotInTheOtherSubmenus()
    {
        AppSettings settings = TestSettings.Default with { InputDevice = "Gammal mikrofon", OutputDevice = TestDevices.Speakers.Name, MonitorOn = true };

        string inOut = Visit(settings, group: 0);
        string music = Visit(settings, group: 1);

        Assert.Contains("Gammal mikrofon (saknas)", inOut);
        Assert.Contains(AudioPreflight.SpeakerWarning, inOut);
        Assert.Contains(SettingTexts.MonitorOffUnsafeOutput, inOut);
        Assert.DoesNotContain(AudioPreflight.SpeakerWarning, music);
        Assert.DoesNotContain(SettingTexts.MonitorOffUnsafeOutput, music);
    }

    [Fact]
    public void ChoosingAnotherOutput_UpdatesTheWarningsAtOnce()
    {
        TestConsole console = Wide();
        Choose(console);
        Choose(console, 1);
        Choose(console, 3); // "", USB Audio, Externa hörlurar, Högtalare
        Leave(console);

        Run(console, TestSettings.Default with { MonitorOn = true });

        // Not with the headphones first; once after the change.
        Assert.Equal(1, Count(console, AudioPreflight.SpeakerWarning));
        Assert.Equal(1, Count(console, SettingTexts.MonitorOffUnsafeOutput));
    }

    [Fact]
    public void EveryPage_Fits80Columns()
    {
        AppSettings longest = TestSettings.Default with
        {
            Key = "F#",
            Mode = "Mixolydian",
            HarmonyStyle = "Campfire",
            RhythmPattern = "Arpeggio",
            Bpm = 240,
            ChordChangesPerBar = "Beat",
            ChordChangeSensitivity = "Medium",
            MonitorOn = true,
            MonitorLevelPercent = 100,
            RecordOn = true,
        };
        Store().Save(longest);
        TestConsole console = new TestConsole().Interactive();
        console.Profile.Width = 80;
        Choose(console, MainMenu.Choices.ToList().IndexOf(MainMenu.SettingsChoice));
        foreach (int group in Enumerable.Range(0, SettingsMenu.Groups.Count))
        {
            Choose(console, group);
            console.Input.PushKey(ConsoleKey.Escape);
        }

        console.Input.PushKey(ConsoleKey.Escape);
        Choose(console, MainMenu.Choices.Count - 1);

        new MainMenu(console, Store(), () => new FakeCatalog(), Preflight(), _ => throw new InvalidOperationException("Live mode is not started."), _ => { }, _ => { }).Run();

        // An answered question is erased in a terminal; here its last line stays, with the next table's top on it.
        string[] lines = console.Output.Replace("┌", "\n┌", StringComparison.Ordinal).Split('\n');
        Assert.All(lines, line => Assert.InRange(line.TrimEnd('\r').Length, 0, 80));

        // Each setting is a row of the main table and of its submenu's, and each item is a line of its own.
        Assert.All(SettingsMenu.AllSettings, name => Assert.True(lines.Count(line => line.StartsWith($"│ {name} ", StringComparison.Ordinal)) >= 2, name));
        string[] items = [.. MainMenu.Choices, .. SettingsMenu.AllSettings, .. SettingsMenu.Groups.Select(group => group.Name), SettingsMenu.BackChoice];
        Assert.All(items, item => Assert.Contains(lines, line => line.Trim(' ', '>', '\r') == item));
    }

    // The output of opening one submenu and leaving it again.
    private string Visit(AppSettings settings, int group)
    {
        TestConsole console = Wide();
        Choose(console, group);
        Leave(console);
        Run(console, settings);
        return console.Output;
    }

    private static int Count(TestConsole console, string text)
    {
        return console.Output.Split(text).Length - 1;
    }

    private static void GoBack(TestConsole console, bool esc, int backItem)
    {
        if (esc)
        {
            console.Input.PushKey(ConsoleKey.Escape);
        }
        else
        {
            Choose(console, backItem);
        }
    }

    private static AudioPreflight Preflight()
    {
        return TestPreflight.Create(routes: new FakeRoutes(name => name == TestDevices.Speakers.Name ? TestPreflight.Speakers : TestPreflight.HeadphoneJack));
    }

    private SettingsStore Store()
    {
        return new SettingsStore(SettingsStore.BundledDefaultsPath, Path.Combine(_folder, "usersettings.json"));
    }

    // Runs the settings page as the main menu opens it, with the devices read.
    private AppSettings Run(TestConsole console, AppSettings settings)
    {
        MenuDevices devices = new(console, () => new FakeCatalog(), Preflight());
        devices.Read(settings);
        return new SettingsMenu(console, Store(), devices).Run(settings);
    }
}
