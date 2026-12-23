using System.Text;

namespace Csps.LegacyMigration.Guards;

/// <summary>
/// The owner's only way to give the live connection string (16 D-19): typing is not shown, the text stays in memory, and nothing is logged or
/// written. Input that is piped gives nothing, so a script cannot feed it. The same file reads the one visible line the owner types back to
/// confirm the database name (16 D-21). Both prompts poll for a key, so a cancel (Ctrl+C) stops the wait on the first press.
/// </summary>
internal static class HiddenPrompt
{
    /// <summary>The label shown before the hidden typing, on the error stream so redirected output stays clean.</summary>
    internal const string Label = "Connection string (hidden): ";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    /// <summary>Reads the connection string from the console with the typing hidden.</summary>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The typed text, or null when the input is redirected or the wait was cancelled.</returns>
    public static string? ReadFromConsole(CancellationToken cancellationToken) =>
        Read(Console.IsInputRedirected, ReadKeyIfWaiting, Console.Error, cancellationToken);

    /// <summary>Reads one visible line from the console.</summary>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The typed line, or null when the input is redirected or the wait was cancelled.</returns>
    public static string? ReadTypedLine(CancellationToken cancellationToken) =>
        ReadVisible(Console.IsInputRedirected, ReadKeyIfWaiting, Console.Out, cancellationToken);

    /// <summary>
    /// Reads keys until Enter. Only the label and a final line break are written: what is typed is never echoed. Backspace removes the last
    /// character and control keys are ignored.
    /// </summary>
    /// <param name="inputRedirected">True when the input is piped or from a file.</param>
    /// <param name="readKey">Reads one key without showing it, or gives nothing when no key waits.</param>
    /// <param name="prompt">Where the label goes.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The typed text, or null when the input is redirected or the wait was cancelled.</returns>
    internal static string? Read(bool inputRedirected, Func<ConsoleKeyInfo?> readKey, TextWriter prompt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        ArgumentNullException.ThrowIfNull(prompt);

        if (inputRedirected)
        {
            return null;
        }

        prompt.Write(Label);
        var typed = ReadLoop(readKey, echo: null, cancellationToken);
        prompt.WriteLine();
        return typed;
    }

    /// <summary>Reads one visible line: each typed character is shown, Backspace removes the last one, and control keys are ignored.</summary>
    /// <param name="inputRedirected">True when the input is piped or from a file.</param>
    /// <param name="readKey">Reads one key without showing it, or gives nothing when no key waits.</param>
    /// <param name="echo">Where the typed characters are shown.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>The typed line, or null when the input is redirected or the wait was cancelled.</returns>
    internal static string? ReadVisible(bool inputRedirected, Func<ConsoleKeyInfo?> readKey, TextWriter echo, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(readKey);
        ArgumentNullException.ThrowIfNull(echo);

        if (inputRedirected)
        {
            return null;
        }

        var typed = ReadLoop(readKey, echo, cancellationToken);
        echo.WriteLine();
        return typed;
    }

    private static ConsoleKeyInfo? ReadKeyIfWaiting() => Console.KeyAvailable ? Console.ReadKey(intercept: true) : null;

    // One loop for both prompts. It waits on the cancellation token between polls, so a cancel ends the wait at once.
    private static string? ReadLoop(Func<ConsoleKeyInfo?> readKey, TextWriter? echo, CancellationToken cancellationToken)
    {
        var typed = new StringBuilder();
        while (!cancellationToken.IsCancellationRequested)
        {
            if (readKey() is not { } key)
            {
                cancellationToken.WaitHandle.WaitOne(PollInterval);
                continue;
            }

            if (key.Key == ConsoleKey.Enter)
            {
                return typed.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (typed.Length > 0)
                {
                    typed.Length--;
                    echo?.Write("\b \b");
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                typed.Append(key.KeyChar);
                echo?.Write(key.KeyChar);
            }
        }

        return null;
    }
}
