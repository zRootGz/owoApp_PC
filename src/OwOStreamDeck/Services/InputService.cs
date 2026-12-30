using System.Runtime.InteropServices;
using System.Windows.Forms;
using OwOStreamDeck.Models;

namespace OwOStreamDeck.Services;

public class InputService
{
    public static bool SendCommandToDiscord(string commandText, IntPtr discordHwnd)
    {
        if (string.IsNullOrWhiteSpace(commandText))
            return false;

        if (discordHwnd == IntPtr.Zero || !DiscordService.IsWindow(discordHwnd))
            return false;

        try
        {
            // Notify clipboard monitor before writing command text so self-dispatched commands are ignored
            ClipboardMonitorService.NotifySelfDispatched(commandText);

            // Set clipboard text safely with retry (handles occasional clipboard lock by other processes)
            bool clipboardSet = false;
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    Clipboard.SetText(commandText, TextDataFormat.UnicodeText);
                    clipboardSet = true;
                    break;
                }
                catch (ExternalException)
                {
                    Thread.Sleep(10);
                }
            }

            if (!clipboardSet)
                return false;

            // Ensure Discord window is foreground
            DiscordService.EnsureDiscordFocused(discordHwnd);

            // Jitter delay between 30ms and 80ms to prevent race conditions with Electron input receiver
            int jitterDelay = Random.Shared.Next(30, 81);
            Thread.Sleep(jitterDelay);

            // Send Paste (Ctrl+V) and Enter
            SendKeys.SendWait("^v{ENTER}");
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to send command '{commandText}': {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> ExecuteSequenceAsync(
        List<SequenceStep> steps,
        IntPtr discordHwnd,
        CancellationToken cancellationToken = default)
    {
        if (steps == null || steps.Count == 0)
            return false;

        for (int i = 0; i < steps.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            var step = steps[i];
            bool sent = SendCommandToDiscord(step.CommandText, discordHwnd);
            if (!sent)
                return false;

            if (step.DelayAfterMs > 0 && i < steps.Count - 1)
            {
                try
                {
                    await Task.Delay(step.DelayAfterMs, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
