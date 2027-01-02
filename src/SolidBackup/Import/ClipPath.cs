using System.Text;

namespace SolidBackup.Import;

/// <summary>
/// A path as typed, or as the terminal pastes it when a file is dragged in from Finder (E8-4): surrounding quotes are
/// removed (with the shell's <c>'\''</c> for a quote inside single quotes), backslash escapes such as <c>\ </c> are
/// undone, and a leading <c>~</c> is the home folder. Spaces around the path are dropped, but not an escaped one.
/// Windows's terminals paste by other rules (<see cref="ParseWindows"/>).
/// </summary>
public static class ClipPath
{
    public static string Parse(string typed)
    {
        string path = typed.TrimStart();
        string trimmed = path.TrimEnd();
        if (IsQuoted(trimmed, '\''))
        {
            return Home(trimmed[1..^1].Replace("'\\''", "'", StringComparison.Ordinal), '/');
        }

        if (IsQuoted(trimmed, '"'))
        {
            return Home(trimmed[1..^1], '/');
        }

        return Home(Unescape(path), '/');
    }

    /// <summary>
    /// On Windows a backslash separates folders, so it is never an escape. Windows Terminal puts double quotes around a
    /// dragged file's path, and PowerShell single ones, with <c>''</c> for a quote inside them, and may put <c>&amp;</c> first.
    /// </summary>
    public static string ParseWindows(string typed)
    {
        string path = typed.Trim();
        string called = path.StartsWith('&') ? path[1..].TrimStart() : path;
        if (IsQuoted(called, '"'))
        {
            return Home(called[1..^1], '/', '\\');
        }

        if (IsQuoted(called, '\''))
        {
            return Home(called[1..^1].Replace("''", "'", StringComparison.Ordinal), '/', '\\');
        }

        return Home(path, '/', '\\');
    }

    private static bool IsQuoted(string path, char quote)
    {
        return path.Length >= 2 && path[0] == quote && path[^1] == quote;
    }

    // Undoes backslash escapes; unescaped spaces at the end are dropped.
    private static string Unescape(string path)
    {
        StringBuilder unescaped = new(path.Length);
        int kept = 0;
        for (int i = 0; i < path.Length; i++)
        {
            bool escaped = path[i] == '\\' && i + 1 < path.Length;
            if (escaped)
            {
                i++;
            }

            unescaped.Append(path[i]);
            if (escaped || !char.IsWhiteSpace(path[i]))
            {
                kept = unescaped.Length;
            }
        }

        return unescaped.ToString(0, kept);
    }

    private static string Home(string path, params char[] separators)
    {
        return path == "~" || (path.StartsWith('~') && separators.Contains(path[1]))
            ? Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[1..].TrimStart(separators))
            : path;
    }
}
