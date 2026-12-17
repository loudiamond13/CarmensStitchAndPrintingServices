using System.Text;

namespace Csps.LegacyMigration.Guards;

/// <summary>
/// The owner's only way to give the live connection string (16 D-19): typing is not shown, the text stays in memory, and nothing is logged or
/// written. Input that is piped gives nothing, so a script cannot feed it. The same file reads the one visible line the owner types back to
/// confirm the database name (16 D-21).
/// </summary>
internal static class HiddenPrompt
{
    /// <summary>The label shown before the hidden typing, on the error stream so redirected output stays clean.</summary>
    internal const string Label = "Connection string (hidden): ";

    /// <summary>Reads the connection string from the console with the typing hidden.</summary>
    /// <returns>The typed text, or null when the input is redirected.</returns>
    public static string? ReadFromConsole() => Read(Console.IsInputRedirected, static () => Console.ReadKey(intercept: true), Console.Error);

    /// <summary>Reads one visible line from the console.</summary>
    /// <returns>The typed line, or null when the input is redirected or ended.</returns>
    public static string? ReadTypedLine() => Console.IsInputRedirected ? null : Console.ReadLine();

    /// <summary>
    /// Reads keys until Enter. Only the label and a final line break are written: what is typed is never echoed. Backspace removes the last
    /// character and control keys are ignored.
    /// </summary>
    /// <param name="inputRedirected">True when the input is piped or from a file.</param>
    /// <param name="readKey">Reads one key without showing it.</param>
    /// <param name="prompt">Where the label goes.</param>
    /// <returns>The typed text, or null when the input is redirected.</returns>
    internal static string? Read(bool inputRedirected, Func<ConsoleKeyInfo> readKey, TextWriter prompt)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        ArgumentNullException.ThrowIfNull(prompt);

        if (inputRedirected)
        {
            return null;
        }

        prompt.Write(Label);
        var typed = new StringBuilder();
        while (true)
        {
            var key = readKey();
            if (key.Key == ConsoleKey.Enter)
            {
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (typed.Length > 0)
                {
                    typed.Length--;
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                typed.Append(key.KeyChar);
            }
        }

        prompt.WriteLine();
        return typed.ToString();
    }
}
