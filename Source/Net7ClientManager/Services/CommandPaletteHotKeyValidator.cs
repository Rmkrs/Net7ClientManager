namespace Net7ClientManager.Services;

using System.Text;
using Net7ClientManager.Models;

internal sealed class CommandPaletteHotKeyValidator(
    GameKeyMapLocator keyMapLocator)
{
    private const int ReadAttemptCount = 4;
    private static readonly TimeSpan readRetryDelay =
        TimeSpan.FromMilliseconds(25);

    public async Task<HotKeyValidationResult> ValidateAsync(
        IReadOnlyCollection<ClientInstance> clients,
        Keys hotKey,
        CancellationToken cancellationToken,
        IReadOnlyCollection<string>? allowedConflictingDefinitions = null)
    {
        List<string> details = ["key=" + FormatHotKey(hotKey)];

        HotKeyValidationResult Fail(string error)
        {
            return new HotKeyValidationResult(
                error,
                string.Join("; ", details));
        }

        var keyCode = hotKey & Keys.KeyCode;

        if (keyCode == Keys.None || IsModifierKey(keyCode))
        {
            return Fail("Choose a shortcut that includes a non-modifier key.");
        }

        var clientsByKeyMapPath =
            new Dictionary<string, List<ClientInstance>>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var client in clients)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var path = keyMapLocator.Locate(client);

            if (path == null)
            {
                details.Add(string.Concat(
                    "keymap path unresolved for ",
                    GetClientDisplayName(client)));

                return Fail(string.Concat(
                    "Could not locate keymap.ini for ",
                    GetClientDisplayName(client),
                    ". The shortcut was not changed."));
            }

            if (!clientsByKeyMapPath.TryGetValue(path, out var pathClients))
            {
                pathClients = [];
                clientsByKeyMapPath.Add(path, pathClients);
            }

            pathClients.Add(client);
        }

        if (clientsByKeyMapPath.Count == 0)
        {
            details.Add("no running clients");
            return Fail("Start a game client before changing the shortcut so its game controls can be checked.");
        }

        List<string> conflicts = [];
        List<string> ignoredBindings = [];

        foreach (var entry in clientsByKeyMapPath)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pilots = string.Join(
                ", ",
                entry.Value
                    .Select(GetClientDisplayName)
                    .Distinct(StringComparer.OrdinalIgnoreCase));

            // A pristine client does not materialize keymap.ini until the
            // player changes/saves Control Options; it is then running on its
            // built-in defaults. Check those instead of refusing every key.
            if (!File.Exists(entry.Key))
            {
                details.Add(string.Concat(
                    "keymap=",
                    entry.Key,
                    " (missing, checked built-in defaults)"));

                foreach (var defaultBinding in GameDefaultKeyBindings.All)
                {
                    if (!GameKeyChordParser.TryParse(
                            defaultBinding.Value,
                            out var defaultChord,
                            out _) ||
                        defaultChord == null ||
                        Normalize(defaultChord.KeyData) != Normalize(hotKey))
                    {
                        continue;
                    }

                    var definitionName = GameCommandCatalog
                        .GetDefinitionNames(defaultBinding.Key)[0];

                    if (allowedConflictingDefinitions?.Contains(
                            definitionName,
                            StringComparer.OrdinalIgnoreCase) == true)
                    {
                        continue;
                    }

                    conflicts.Add(
                        string.Concat(
                            "'",
                            definitionName,
                            "' (built-in default) for ",
                            pilots));
                }

                continue;
            }

            var readResult = await ReadKeyMapAsync(
                    entry.Key,
                    cancellationToken)
                .ConfigureAwait(false);

            if (!readResult.Succeeded)
            {
                details.Add(string.Concat("keymap=", entry.Key, " (read failed)"));
                return Fail(string.Concat(
                    readResult.Error,
                    " The shortcut was not changed."));
            }

            if (!GameKeyMapDocument.TryParse(
                    readResult.Text,
                    out var document,
                    out var parseError) ||
                document == null)
            {
                details.Add(string.Concat("keymap=", entry.Key, " (parse failed)"));
                return Fail(string.Concat(
                    "Could not verify game controls in ",
                    entry.Key,
                    ": ",
                    parseError,
                    " The shortcut was not changed."));
            }

            var bindings = document.GetBindings();

            details.Add(string.Concat(
                "keymap=",
                entry.Key,
                " (profile ",
                document.ActiveUserProfile,
                ", ",
                bindings.Count.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                " bindings)"));

            foreach (var binding in bindings)
            {
                if (!GameKeyChordParser.TryParse(
                        binding.SourceText,
                        out var chord,
                        out _))
                {
                    // Joystick, mouse and other non-keyboard bindings (or key
                    // names the parser does not know yet) cannot be compared.
                    // Skipping them keeps one odd binding from blocking every
                    // shortcut; they are listed in the diagnostics instead.
                    if (!LooksLikeMouseBinding(binding.SourceText))
                    {
                        ignoredBindings.Add(string.Concat(
                            binding.DefinitionName,
                            "=",
                            binding.SourceText));
                    }

                    continue;
                }

                if (chord == null ||
                    Normalize(chord.KeyData) != Normalize(hotKey))
                {
                    continue;
                }

                if (allowedConflictingDefinitions?.Contains(
                        binding.DefinitionName,
                        StringComparer.OrdinalIgnoreCase) == true)
                {
                    continue;
                }

                conflicts.Add(
                    string.Concat(
                        "'",
                        binding.DefinitionName,
                        "' (",
                        binding.Slot == 1 ? "primary" : "alternate",
                        ") for ",
                        pilots));
            }
        }

        if (ignoredBindings.Count > 0)
        {
            details.Add(string.Concat(
                "ignored unrecognized bindings: ",
                string.Join(
                    ", ",
                    ignoredBindings.Distinct(StringComparer.OrdinalIgnoreCase))));
        }

        if (conflicts.Count == 0)
        {
            return new HotKeyValidationResult(
                null,
                string.Join("; ", details));
        }

        return Fail(string.Concat(
            FormatHotKey(hotKey),
            " conflicts with game controls: ",
            string.Join("; ", conflicts.Distinct(StringComparer.OrdinalIgnoreCase)),
            ". Choose another shortcut."));
    }

    public static string FormatHotKey(Keys hotKey)
    {
        List<string> parts = [];

        if ((hotKey & Keys.Control) == Keys.Control)
        {
            parts.Add("Ctrl");
        }

        if ((hotKey & Keys.Shift) == Keys.Shift)
        {
            parts.Add("Shift");
        }

        if ((hotKey & Keys.Alt) == Keys.Alt)
        {
            parts.Add("Alt");
        }

        var keyCode = hotKey & Keys.KeyCode;
        parts.Add(FormatKeyCode(keyCode));

        return string.Join("+", parts);
    }

    private static Keys Normalize(Keys keys)
    {
        return (keys & Keys.KeyCode) |
               (keys & (Keys.Control | Keys.Shift | Keys.Alt));
    }

    private static bool IsModifierKey(Keys keyCode)
    {
        return keyCode is
            Keys.ControlKey or
            Keys.LControlKey or
            Keys.RControlKey or
            Keys.ShiftKey or
            Keys.LShiftKey or
            Keys.RShiftKey or
            Keys.Menu or
            Keys.LMenu or
            Keys.RMenu or
            Keys.LWin or
            Keys.RWin;
    }

    private static string FormatKeyCode(Keys keyCode)
    {
        if ((int)keyCode >= (int)Keys.D0 &&
            (int)keyCode <= (int)Keys.D9)
        {
            return ((int)keyCode - (int)Keys.D0)
                .ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if ((int)keyCode >= (int)Keys.NumPad0 &&
            (int)keyCode <= (int)Keys.NumPad9)
        {
            return string.Concat(
                "Keypad ",
                ((int)keyCode - (int)Keys.NumPad0)
                    .ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return keyCode switch
        {
            Keys.OemSemicolon => ";",
            Keys.OemQuotes => "'",
            Keys.Oemcomma => ",",
            Keys.OemMinus => "-",
            Keys.OemPeriod => ".",
            Keys.OemQuestion => "/",
            Keys.OemOpenBrackets => "[",
            Keys.OemPipe => "\\",
            Keys.OemCloseBrackets => "]",
            Keys.Oemtilde => "`",
            Keys.Oemplus => "=",
            Keys.Return => "Enter",
            Keys.Escape => "Esc",
            Keys.Capital => "Caps Lock",
            Keys.PageUp => "Page Up",
            Keys.PageDown => "Page Down",
            _ => keyCode.ToString(),
        };
    }

    private static bool LooksLikeMouseBinding(string sourceText)
    {
        return sourceText.Contains(
            "Mouse",
            StringComparison.OrdinalIgnoreCase);
    }

    private static string GetClientDisplayName(ClientInstance client)
    {
        return string.IsNullOrWhiteSpace(client.LiveCharacterIdentity.Name)
            ? string.Concat(
                "client ",
                client.ProcessId.ToString(
                    System.Globalization.CultureInfo.InvariantCulture))
            : client.LiveCharacterIdentity.Name.Trim();
    }

    private static async Task<KeyMapReadResult> ReadKeyMapAsync(
        string path,
        CancellationToken cancellationToken)
    {
        Exception? lastException = null;

        for (var attempt = 0; attempt < ReadAttemptCount; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using var stream = new FileStream(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete,
                    bufferSize: 4096,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);

                using var reader = new StreamReader(
                    stream,
                    Encoding.UTF8,
                    detectEncodingFromByteOrderMarks: true);

                var text = await reader
                    .ReadToEndAsync(cancellationToken)
                    .ConfigureAwait(false);

                return KeyMapReadResult.Success(text);
            }
            catch (Exception ex) when (
                ex is IOException or UnauthorizedAccessException)
            {
                lastException = ex;

                if (attempt + 1 < ReadAttemptCount)
                {
                    await Task.Delay(
                            readRetryDelay,
                            cancellationToken)
                        .ConfigureAwait(false);
                }
            }
        }

        return KeyMapReadResult.Failure(
            string.Concat(
                "Could not read keymap.ini: ",
                lastException?.Message ?? "unknown file error"));
    }

    private sealed record KeyMapReadResult(
        bool Succeeded,
        string Text,
        string Error)
    {
        public static KeyMapReadResult Success(string text)
        {
            return new KeyMapReadResult(
                Succeeded: true,
                Text: text,
                Error: "");
        }

        public static KeyMapReadResult Failure(string error)
        {
            return new KeyMapReadResult(
                Succeeded: false,
                Text: "",
                Error: error);
        }
    }
}

/// <summary>
/// Outcome of a shortcut check. <see cref="Error"/> is shown to the player;
/// <see cref="Details"/> describes what was checked, for the diagnostics.
/// </summary>
internal sealed record HotKeyValidationResult(
    string? Error,
    string Details);
