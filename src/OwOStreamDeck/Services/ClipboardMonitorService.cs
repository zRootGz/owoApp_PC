using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace OwOStreamDeck.Services;

public class ClipboardMonitorService : IDisposable
{
    private const int DebounceMs = 80;
    private const int SelfDispatchSuppressionMs = 1500;
    private const int MaxReadRetries = 5;
    private const int RetryDelayMs = 20;

    private static readonly object _selfDispatchLock = new();
    private static string? _lastSelfDispatchedText;
    private static DateTime _lastSelfDispatchedUtc = DateTime.MinValue;

    private static readonly Regex WeaponMarkdownRegex = new(
        @"`[A-Z0-9]{4,12}`[^\r\n]*\*\*[^*]+\*\*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WeaponPlainLineRegex = new(
        @"^(?:(?:fabled|legendary|mythic|epic|rare|uncommon|common)\s+)?(?=[A-Z0-9]*\d)[A-Z0-9]{4,12}\s+[A-Za-z][A-Za-z0-9\s'’\-]{1,40}?\s+[\d.]+%\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex TeamBracketRegex = new(
        @"^\s*\[[1-3]\]\s*(?:<[^>]+>\s*)?[a-zA-Z0-9_\-]+",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex TeamNumberedRegex = new(
        @"^\s*[1-3]\.\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*\*\*[^*]+\*\*",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Regex DiscordEmoteCountRegex = new(
        @"<a?:[a-zA-Z0-9_\-]+:\d+>\s*(?:[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NativeEmoteSuperscriptRegex = new(
        @":[a-zA-Z0-9_\-]+:\s*[⁰¹²³⁴⁵⁶⁷⁸⁹]+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly Action<string, bool> _onStatusUpdate;
    private CancellationTokenSource? _debounceCts;
    private string? _lastProcessedHash;
    private bool _disposed;

    public bool IsEnabled { get; set; }

    public ClipboardMonitorService(bool initialEnabled, Action<string, bool> onStatusUpdate)
    {
        IsEnabled = initialEnabled;
        _onStatusUpdate = onStatusUpdate;
    }

    /// <summary>
    /// Called by InputService right before writing an OwO command to the clipboard
    /// so the monitor ignores app-generated clipboard updates.
    /// </summary>
    public static void NotifySelfDispatched(string commandText)
    {
        if (string.IsNullOrWhiteSpace(commandText)) return;
        lock (_selfDispatchLock)
        {
            _lastSelfDispatchedText = commandText.Trim();
            _lastSelfDispatchedUtc = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Invoked from MainForm.WndProc on WM_CLIPBOARDUPDATE (UI STA thread).
    /// </summary>
    public void OnClipboardUpdate()
    {
        if (_disposed || !IsEnabled)
            return;

        _debounceCts?.Cancel();
        _debounceCts?.Dispose();
        _debounceCts = new CancellationTokenSource();
        var token = _debounceCts.Token;

        _ = ProcessClipboardUpdateAsync(token);
    }

    private async Task ProcessClipboardUpdateAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(DebounceMs, token);
            if (token.IsCancellationRequested || _disposed || !IsEnabled)
                return;

            string? text = await ReadClipboardTextSafelyAsync(token);
            if (string.IsNullOrWhiteSpace(text))
                return;

            string trimmed = text.Trim();

            if (IsSelfDispatchedOrCommand(trimmed))
                return;

            string hash = ComputeSha256(trimmed);
            if (string.Equals(hash, _lastProcessedHash, StringComparison.Ordinal))
                return;

            if (!LooksLikeOwOResponse(trimmed))
                return;

            _lastProcessedHash = hash;

            var result = InventoryService.Instance.ParseTextAndSync(trimmed);
            if (result.Success)
            {
                string cleanMsg = result.Message.TrimStart('✅', ' ');
                _onStatusUpdate($"🔄 Tự động đồng bộ: {cleanMsg}", false);
            }
        }
        catch (OperationCanceledException)
        {
            // Debounced by a newer clipboard event
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ClipboardMonitorService error: {ex.Message}");
        }
    }

    private static async Task<string?> ReadClipboardTextSafelyAsync(CancellationToken token)
    {
        for (int attempt = 0; attempt < MaxReadRetries; attempt++)
        {
            if (token.IsCancellationRequested)
                return null;

            try
            {
                if (!Clipboard.ContainsText())
                    return null;

                return Clipboard.GetText();
            }
            catch (ExternalException)
            {
                // Clipboard temporarily locked by another process (e.g., Discord/Electron)
                await Task.Delay(RetryDelayMs, token);
            }
            catch (ThreadStateException)
            {
                return null;
            }
        }

        return null;
    }

    private static bool IsSelfDispatchedOrCommand(string trimmedText)
    {
        lock (_selfDispatchLock)
        {
            if (!string.IsNullOrEmpty(_lastSelfDispatchedText) &&
                (DateTime.UtcNow - _lastSelfDispatchedUtc).TotalMilliseconds <= SelfDispatchSuppressionMs &&
                string.Equals(trimmedText, _lastSelfDispatchedText, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // Ignore single-line OwO chat commands (e.g. "owoh", "owow", "owosg all", "owo team add cow")
        if (!trimmedText.Contains('\n') && !trimmedText.Contains('\r') &&
            trimmedText.Length <= 120 &&
            trimmedText.StartsWith("owo", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    public static bool LooksLikeOwOResponse(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length < 8)
            return false;

        // 1. Weapon markdown listing or plain-text rendered weapon lines
        if (WeaponMarkdownRegex.IsMatch(text) || WeaponPlainLineRegex.IsMatch(text))
            return true;

        // 2. Active Team view (owot / owo team)
        if (text.Contains("'s team", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Team Filters", StringComparison.OrdinalIgnoreCase) ||
            TeamBracketRegex.IsMatch(text) ||
            TeamNumberedRegex.IsMatch(text))
            return true;

        // 3. Zoo / Inventory responses with Discord emotes or superscript counts
        if (DiscordEmoteCountRegex.IsMatch(text) || NativeEmoteSuperscriptRegex.IsMatch(text))
            return true;

        // 4. Plain-text Zoo / Inventory headers containing countable entries
        if ((text.Contains("'s zoo", StringComparison.OrdinalIgnoreCase) ||
             text.Contains("Inventory", StringComparison.OrdinalIgnoreCase)) &&
            Regex.IsMatch(text, @"\b[a-zA-Z0-9_\-]{2,}\s*(?:x|:)\s*\d+", RegexOptions.IgnoreCase))
            return true;

        return false;
    }

    private static string ComputeSha256(string input)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            _debounceCts?.Cancel();
            _debounceCts?.Dispose();
            _debounceCts = null;
        }
        catch
        {
        }
    }
}
