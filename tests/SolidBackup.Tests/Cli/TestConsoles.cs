using Spectre.Console.Testing;

namespace SolidBackup.Tests.Cli;

internal static class TestConsoles
{
    /// <summary>An interactive test console wide enough that no message wraps.</summary>
    public static TestConsole Wide()
    {
        TestConsole console = new TestConsole().Interactive();
        console.Profile.Width = 400;
        return console;
    }

    /// <summary>Moves down from where the prompt starts and picks that item.</summary>
    public static void Choose(TestConsole console, int down = 0)
    {
        foreach (int _ in Enumerable.Range(0, down))
        {
            console.Input.PushKey(ConsoleKey.DownArrow);
        }

        console.Input.PushKey(ConsoleKey.Enter);
    }

    /// <summary>Leaves a settings submenu, where an answered question leads, and then the settings page, with Esc.</summary>
    public static void Leave(TestConsole console)
    {
        console.Input.PushKey(ConsoleKey.Escape);
        console.Input.PushKey(ConsoleKey.Escape);
    }
}
