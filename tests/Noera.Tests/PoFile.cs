namespace Noera.Tests;

using System.Text;

/// <summary>One translation entry of a PO file, as written in the file.</summary>
/// <param name="Key">The <c>msgid</c>.</param>
/// <param name="Text">The <c>msgstr</c>, unescaped.</param>
/// <param name="IsFuzzy">Whether a <c>#,</c> flag line marks the entry <c>fuzzy</c>.</param>
/// <param name="Line">The line the entry's <c>msgid</c> is on, for messages.</param>
public sealed record PoEntry(string Key, string Text, bool IsFuzzy, int Line);

/// <summary>
/// Reads the entries of a monolingual PO file as the file states them, independent of what
/// Godot makes of it. The header entry and obsolete (<c>#~</c>) entries are left out.
/// </summary>
/// <remarks>
/// Only <c>#,</c> flag lines decide fuzziness. Godot also skips an entry after any other comment
/// containing "fuzzy"; the translation check catches that by comparing these entries with
/// what Godot loads.
/// </remarks>
public static class PoFile
{
    /// <exception cref="FormatException">The file uses a construct the game's PO files don't.</exception>
    public static IReadOnlyList<PoEntry> Parse(string text)
    {
        var entries = new List<PoEntry>();
        var fuzzy = false;
        string? key = null;
        var keyLine = 0;
        StringBuilder? current = null;
        StringBuilder? msgstr = null;

        void Flush()
        {
            if (key is not null && msgstr is not null && key.Length > 0)
            {
                entries.Add(new PoEntry(key, msgstr.ToString(), fuzzy, keyLine));
            }

            fuzzy = false;
            key = null;
            current = null;
            msgstr = null;
        }

        var lines = text.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var lineNumber = i + 1;
            var line = lines[i].Trim();

            if (line.Length == 0)
            {
                Flush();
            }
            else if (line.StartsWith("#~", StringComparison.Ordinal))
            {
                // Obsolete entry: neither Godot nor Weblate uses it.
            }
            else if (line.StartsWith('#'))
            {
                if (msgstr is not null)
                {
                    Flush();
                }

                if (line.StartsWith("#,", StringComparison.Ordinal)
                    && line[2..].Split(',').Any(flag => flag.Trim() == "fuzzy"))
                {
                    fuzzy = true;
                }
            }
            else if (line.StartsWith("msgid ", StringComparison.Ordinal))
            {
                if (msgstr is not null)
                {
                    Flush();
                }

                current = new StringBuilder(Unquote(line["msgid ".Length..], lineNumber));
                keyLine = lineNumber;
            }
            else if (line.StartsWith("msgstr ", StringComparison.Ordinal))
            {
                if (current is null)
                {
                    throw new FormatException($"line {lineNumber}: msgstr without msgid");
                }

                key = current.ToString();
                msgstr = new StringBuilder(Unquote(line["msgstr ".Length..], lineNumber));
                current = msgstr;
            }
            else if (line.StartsWith('"'))
            {
                if (current is null)
                {
                    throw new FormatException($"line {lineNumber}: string outside an entry");
                }

                current.Append(Unquote(line, lineNumber));
            }
            else
            {
                // msgctxt and plurals would need their own handling in the check.
                throw new FormatException($"line {lineNumber}: unsupported line '{line}'");
            }
        }

        Flush();
        return entries;
    }

    private static string Unquote(string quoted, int lineNumber)
    {
        quoted = quoted.Trim();
        if (quoted.Length < 2 || quoted[0] != '"' || quoted[^1] != '"')
        {
            throw new FormatException($"line {lineNumber}: expected a quoted string");
        }

        var result = new StringBuilder();
        for (var i = 1; i < quoted.Length - 1; i++)
        {
            var c = quoted[i];
            if (c != '\\')
            {
                result.Append(c);
                continue;
            }

            if (++i >= quoted.Length - 1)
            {
                throw new FormatException($"line {lineNumber}: dangling backslash");
            }

            result.Append(quoted[i] switch
            {
                'n' => '\n',
                't' => '\t',
                'r' => '\r',
                '"' => '"',
                '\\' => '\\',
                var other => throw new FormatException($"line {lineNumber}: unknown escape \\{other}"),
            });
        }

        return result.ToString();
    }
}
