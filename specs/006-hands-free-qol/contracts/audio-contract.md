# Contract: Cooldown Audio Cue

**Feature**: Hands-Free Quality of Life  
**Spec**: [specs/006-hands-free-qol/spec.md](file:///d:/Downloads/owoUI/specs/006-hands-free-qol/spec.md)  
**Date**: 2026-11-22

---

## 1. Cooldown Completion Notification Contract

### Event Definition
In `CooldownManager`:
```csharp
public event Action<string>? CooldownCompleted;
```

### Event Triggering
In `CooldownManager.TriggerCommandAsync`:
- When `RemainingSeconds` reaches 0 and `!cts.IsCancellationRequested`:
```csharp
ResetButtonState(state);
CooldownCompleted?.Invoke(model.Id);
```
- When `ResetAll()` or user cancellation is invoked:
`CooldownCompleted` MUST NOT be fired.

---

## 2. Audio Playback Handler

In `MainForm`:
```csharp
private bool _isSoundEnabled = true;

private void OnCooldownCompleted(string commandId)
{
    if (!_isSoundEnabled)
        return;

    if (commandId is "combo_hb" or "pray")
    {
        try
        {
            System.Media.SystemSounds.Asterisk.Play();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Audio cue playback failed: {ex.Message}");
        }
    }
}
```

---

## 3. UI Toggle Contract

- Location: Header panel of `MainForm`, adjacent to `_btnResetAll`.
- Size: `26 x 26` px.
- Icons:
  - Enabled: `🔊` (ForeColor = `TextHeader`, Hover = `StandardButtonHover`)
  - Disabled: `🔇` (ForeColor = `TextMuted`, Hover = `StandardButtonHover`)
- Action: Toggles `_isSoundEnabled = !_isSoundEnabled`.
