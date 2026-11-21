using System.Collections.Concurrent;
using System.Windows.Forms;
using OwOStreamDeck.Models;
using OwOStreamDeck.UI;

namespace OwOStreamDeck.Services;

public class ButtonStateHolder
{
    public List<Button> Controls { get; } = new();
    public CommandItem Model { get; init; } = null!;
    public CancellationTokenSource? Cts { get; set; }
    public bool IsExecuting { get; set; } = false;
    public int RemainingSeconds { get; set; } = 0;
}

public class CooldownManager
{
    private readonly ConcurrentDictionary<string, ButtonStateHolder> _buttonStates = new();

    public event Action<string>? CooldownCompleted;

    public void RegisterButton(Button button, CommandItem item)
    {
        var holder = _buttonStates.GetOrAdd(item.Id, _ => new ButtonStateHolder
        {
            Model = item
        });

        lock (holder.Controls)
        {
            if (!holder.Controls.Contains(button))
            {
                holder.Controls.Add(button);
            }
        }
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

        var model = state.Model;

        try
        {
            // Immediately lock button
            lock (state.Controls)
            {
                foreach (var btn in state.Controls)
                {
                    UpdateControlOnUi(btn, () =>
                    {
                        btn.Enabled = false;
                        DarkTheme.ApplyButtonStyle(btn, model.IsPrimary, isCooldown: true);
                        btn.Text = $"{model.Label} (...)";
                    });
                }
            }

            // Execute the dispatch action (single command or composite sequence with delay)
            bool dispatched = await dispatchAction(cts.Token).ConfigureAwait(false);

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
                lock (state.Controls)
                {
                    foreach (var btn in state.Controls)
                    {
                        UpdateControlOnUi(btn, () =>
                        {
                            btn.Text = $"{model.Label} ({state.RemainingSeconds}s)";
                        });
                    }
                }

                await Task.Delay(1000, cts.Token).ConfigureAwait(false);
                state.RemainingSeconds--;
            }

            // Restore button to idle state
            ResetButtonState(state);

            if (!cts.IsCancellationRequested)
            {
                CooldownCompleted?.Invoke(model.Id);
            }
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
        var model = state.Model;

        lock (state.Controls)
        {
            foreach (var btn in state.Controls)
            {
                UpdateControlOnUi(btn, () =>
                {
                    btn.Text = model.Label;
                    DarkTheme.ApplyButtonStyle(btn, model.IsPrimary, isCooldown: false);
                    btn.Enabled = true;
                });
            }
        }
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
