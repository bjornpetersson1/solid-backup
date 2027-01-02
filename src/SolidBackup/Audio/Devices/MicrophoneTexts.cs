namespace SolidBackup.Audio.Devices;

/// <summary>What the microphone check tells the user, which differs between the operating systems.</summary>
/// <param name="Blocked">Why audio cannot start, and how to allow the microphone.</param>
/// <param name="FirstUse">Shown when the system has not asked the user yet; null on a system that never asks.</param>
public sealed record MicrophoneTexts(string Blocked, string? FirstUse)
{
    public const string UnknownTerminal = "terminalappen";

    // E2-1: on first use the open blocks until the dialog is answered, and may then fail once.
    public const string MacOSFirstUse = "macOS frågar efter mikrofonåtkomst – svara i dialogen. Om ljudet inte startar, kör igen.";

    /// <summary>Windows has one switch for the computer, one for all apps and one for desktop apps, such as this one.</summary>
    public static MicrophoneTexts Windows { get; } = new(
        "Windows blockerar mikrofonen. Öppna Inställningar → Sekretess och säkerhet → Mikrofon, slå på åtkomsten "
            + "både för datorn, för appar och för skrivbordsappar, och försök sedan igen.",
        FirstUse: null);

    /// <summary>macOS gives the access to the terminal app that runs the process.</summary>
    public static MicrophoneTexts ForMacOS(string terminalName)
    {
        // Terminal names such as "iTerm" keep their case; only the generic fallback is capitalised.
        string sentenceStart = terminalName == UnknownTerminal ? "Terminalappen" : terminalName;
        return new MicrophoneTexts(
            $"{sentenceStart} har inte tillgång till mikrofonen. Öppna Systeminställningar → Integritet och säkerhet → "
                + $"Mikrofon, slå på {terminalName} och starta sedan om {terminalName}.",
            MacOSFirstUse);
    }

    /// <summary>The terminal app as the user knows it, from TERM_PROGRAM.</summary>
    public static string TerminalName(string? termProgram)
    {
        return termProgram switch
        {
            "Apple_Terminal" => "Terminal",
            "iTerm.app" => "iTerm",
            "vscode" => "Visual Studio Code",
            _ => UnknownTerminal,
        };
    }
}
