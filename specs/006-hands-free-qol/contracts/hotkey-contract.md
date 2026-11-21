# Contract: Global Hotkeys (Win32 P/Invoke & Message Dispatch)

**Feature**: Hands-Free Quality of Life  
**Spec**: [specs/006-hands-free-qol/spec.md](file:///d:/Downloads/owoUI/specs/006-hands-free-qol/spec.md)  
**Date**: 2026-11-22

---

## 1. P/Invoke Signatures

```csharp
[DllImport("user32.dll", SetLastError = true)]
private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

[DllImport("user32.dll", SetLastError = true)]
private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
```

### Constants
```csharp
private const int WM_HOTKEY = 0x0312;
private const uint MOD_NONE = 0x0000;
private const uint VK_F1 = 0x70;
private const uint VK_F2 = 0x71;
private const int HOTKEY_ID_F1 = 1;
private const int HOTKEY_ID_F2 = 2;
```

---

## 2. Dispatch Contract & Flow

When Windows sends `WM_HOTKEY` to `MainForm.WndProc`:

```csharp
protected override void WndProc(ref Message m)
{
    if (m.Msg == WM_HOTKEY)
    {
        int hotkeyId = m.WParam.ToInt32();
        switch (hotkeyId)
        {
            case HOTKEY_ID_F1:
                _streamDeckControl.TriggerCommandById("combo_hb");
                break;
            case HOTKEY_ID_F2:
                _streamDeckControl.TriggerCommandById("pray");
                break;
        }
    }
    base.WndProc(ref m);
}
```

### Guard Conditions
In `_streamDeckControl.TriggerCommandById(string commandId)`:
1. Find registered `CommandItem` for `commandId`.
2. Check `_cooldownManager.IsInCooldown(commandId)`.
3. If `true`: Exit silently (do NOT send to Discord, do NOT interrupt active countdown).
4. If `false`: Execute command dispatch action immediately and start countdown.
