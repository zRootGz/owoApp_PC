using System.Collections.Concurrent;
using System.Windows.Forms;
using OwOStreamDeck.Models;
using OwOStreamDeck.UI;

namespace OwOStreamDeck.Services;

public class ButtonStateHolder
{
    public Button Control { get; init; } = null!;
    public CommandItem Model { get; init; } = null!;
    public CancellationTokenSource? Cts { get; set; }
    public bool IsExecuting { get; set; } = false;
    public int RemainingSeconds { get; set; } = 0;
}

public class CooldownManager
{
    private readonly ConcurrentDictionary<string, ButtonStateHolder> _buttonStates = new();

    public void RegisterButton(Button button, CommandItem item)
    {
        _buttonStates[item.Id] = new ButtonStateHolder
        {
            Control = button,
            Model = item
        };
    }

    public bool IsInCooldown(string buttonId)
    {
        return _buttonStates.TryGetValue(buttonId, out var state) && (state.RemainingSeconds > 0 || state.IsExecuting);
    }

    public async Task TriggerCommandAsync(string buttonId, Func<CancellationToken, Task<bool>> dispatchAction)
    {
        if (!_buttonStates.TryGetValue(buttonId, out var state))
            return;

        // Prevent double click or reentrancy
        if (state.IsExecuting || state.RemainingSeconds > 0)
            return;

        state.IsExecuting = true;
        var cts = new CancellationTokenSource();
        state.Cts = cts;

        var btn = state.Control;
        var model = state.Model;

        try
        {
            // Immediately lock button
            UpdateControlOnUi(btn, () =>
            {
                btn.Enabled = false;
                DarkTheme.ApplyButtonStyle(btn, model.IsPrimary, isCooldown: true);
                btn.Text = $"{model.Label} (...)";
            });

            // Execute the dispatch action (single command or composite sequence with delay)
            bool dispatched = await dispatchAction(cts.Token);

            if (cts.IsCancellationRequested || !dispatched)
            {
                // Reset immediately if cancelled or dispatch failed
                ResetButtonState(state);
                return;
            }

            // Begin cooldown countdown loop
            state.RemainingSeconds = model.CooldownSeconds;

            while (state.RemainingSeconds > 0 && !cts.IsCancellationRequested)
            {
                UpdateControlOnUi(btn, () =>
                {
                    btn.Text = $"{model.Label} ({state.RemainingSeconds}s)";
                });

                await Task.Delay(1000, cts.Token);
                state.RemainingSeconds--;
            }

            // Restore button to idle state
            ResetButtonState(state);
        }
        catch (OperationCanceledException)
        {
            // Reset was triggered
            ResetButtonState(state);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error in TriggerCommandAsync for {buttonId}: {ex.Message}");
            ResetButtonState(state);
        }
        finally
        {
            state.IsExecuting = false;
        }
    }

    public void ResetAll()
    {
        foreach (var kvp in _buttonStates)
        {
            var state = kvp.Value;
            try
            {
                state.Cts?.Cancel();
                state.Cts?.Dispose();
                state.Cts = null;
            }
            catch
            {
            }

            ResetButtonState(state);
        }
    }

    private static void ResetButtonState(ButtonStateHolder state)
    {
        state.RemainingSeconds = 0;
        state.IsExecuting = false;
        var btn = state.Control;
        var model = state.Model;

        UpdateControlOnUi(btn, () =>
        {
            btn.Text = model.Label;
            DarkTheme.ApplyButtonStyle(btn, model.IsPrimary, isCooldown: false);
            btn.Enabled = true;
        });
    }

    private static void UpdateControlOnUi(Control control, Action action)
    {
        if (control.IsDisposed || !control.IsHandleCreated)
            return;

        if (control.InvokeRequired)
        {
            try
            {
                control.BeginInvoke(action);
            }
            catch (ObjectDisposedException)
            {
            }
        }
        else
        {
            action();
        }
    }
}
