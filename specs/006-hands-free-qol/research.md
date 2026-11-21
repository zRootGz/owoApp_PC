# Research & Architectural Decisions: Hands-Free Quality of Life (v1.2.0)

**Feature**: Hands-Free Quality of Life (Global Hotkeys, Cooldown Audio Cue, Mini Mode)  
**Spec**: [specs/006-hands-free-qol/spec.md](file:///d:/Downloads/owoUI/specs/006-hands-free-qol/spec.md)  
**Date**: 2026-11-22

---

## 1. Global Hotkeys Integration (Windows API)

### Decision
Implement global hotkey registration directly in `MainForm.cs` using native Win32 P/Invoke APIs (`RegisterHotKey` and `UnregisterHotKey` from `user32.dll`) and intercepting `WM_HOTKEY (0x0312)` in `WndProc`.

- **Key Mappings**:
  - `HOTKEY_ID_F1 = 1`: `VK_F1 (0x70)`, modifiers `MOD_NONE (0x0000)` -> Targets `"combo_hb"` ("⚡ Combo Hunt+Battle [F1]")
  - `HOTKEY_ID_F2 = 2`: `VK_F2 (0x71)`, modifiers `MOD_NONE (0x0000)` -> Targets `"pray"` ("Pray [F2]")
- **Lifecycle Management**:
  - Registered in `OnHandleCreated(EventArgs e)`
  - Safely unregistered in `OnFormClosed(FormClosedEventArgs e)`
- **Cooldown & Spam Prevention**:
  - Upon receiving `WM_HOTKEY`, the handler checks `_cooldownManager.IsInCooldown(cmdId)`.
  - If cooldown is active (> 0s) or dispatch action is executing, the event is immediately discarded without queuing or sending keystrokes.

### Rationale
- Win32 `RegisterHotKey` is the standard, lightweight, and native Windows method for system-wide hotkeys without needing low-level keyboard hooks (`WH_KEYBOARD_LL`) or external dependencies.
- Zero CPU overhead while waiting for keypresses (event-driven via Windows Message loop).
- Clean deregistration ensures no lingering keys remain registered after application close.

### Alternatives Considered
- *Low-level Keyboard Hook (`SetWindowsHookEx` with `WH_KEYBOARD_LL`)*: Requires global DLL injection or a continuous hook callback on every key press in the entire OS. Can trigger false positives in antivirus heuristics and adds unnecessary complexity.
- *Active Form `KeyPreview`*: Only works when the application form has active focus. Fails when user is working in Discord or web browsers.

---

## 2. Cooldown Audio Cue Implementation

### Decision
Use .NET built-in `System.Media.SystemSounds.Asterisk.Play()` triggered by a new `CooldownCompleted` event in `CooldownManager`.

- **Audio Cue Trigger Mechanism**:
  - Add `public event Action<string>? CooldownCompleted;` to `CooldownManager`.
  - In `TriggerCommandAsync`, when the countdown loop reaches `RemainingSeconds == 0` without cancellation (`!cts.IsCancellationRequested`), fire `CooldownCompleted?.Invoke(model.Id)`.
  - In `MainForm`, listen to `CooldownCompleted`. If `_isSoundEnabled == true` and `cmdId is "combo_hb" or "pray"`, call `System.Media.SystemSounds.Asterisk.Play()`.
- **Title Bar Audio Toggle**:
  - Add `_btnAudioToggle` on `MainForm` header next to `_btnResetAll`.
  - Displays `🔊` (accent hover, active) or `🔇` (muted color).
  - Toggling switches boolean `_isSoundEnabled` and updates button text/tooltip.

### Rationale
- `SystemSounds.Asterisk` (or `SystemSounds.Beep`) produces a clean, recognizable, pleasant Windows notification chime that requires **zero external `.wav` files** in the build output, avoiding path resolution bugs and reducing binary size.
- Restricting notification sounds specifically to `"combo_hb"` and `"pray"` completely avoids audio fatigue from frequent minor commands (e.g., minigames or quick sells).

### Alternatives Considered
- *Bundled custom `.wav` sound file with `SoundPlayer`*: Requires embedding audio resources into assembly or copying files to output directory, complicating single-file deployments.
- *Console `Console.Beep()`*: Can block the execution thread or produce a harsh, dated PC speaker beep.

---

## 3. Mini Mode (Compact View) Architecture

### Decision
Implement a synchronized dual-layout architecture between `MainForm` and `StreamDeckControl`:

- **MainForm Responsibilities**:
  - Track `bool _isMiniMode = false` and `Size _normalSize = new Size(360, 540)`.
  - Add Mini Mode toggle button `_btnMiniMode` on header displaying `🗕` (enter mini) / `🗖` (exit mini).
  - When switching to Mini Mode:
    - Save current size if in normal mode.
    - Set `_tabBarPanel.Visible = false` and `_statusPanel.Visible = false`.
    - Tell `StreamDeckControl.SetMiniMode(true)`.
    - Adjust `MainForm.MinimumSize = new Size(360, 105)`, `MainForm.Size = new Size(360, 105)`.
  - When returning to Normal Mode:
    - Tell `StreamDeckControl.SetMiniMode(false)`.
    - Set `_tabBarPanel.Visible = true` and `_statusPanel.Visible = true`.
    - Restore `MainForm.MinimumSize = new Size(360, 480)`, `MainForm.Size = _normalSize`.
- **StreamDeckControl Responsibilities**:
  - Introduce `_miniContainer` (Panel, Height = 48) containing two `CommandButton`s side-by-side:
    - `_btnMiniCombo` ("⚡ Combo [F1]", Width = 148, Height = 36)
    - `_btnMiniPray` ("Pray [F2]", Width = 148, Height = 36)
  - When `SetMiniMode(true)`:
    - Hide `_scrollPanel` (which holds all regular group cards).
    - Show `_miniContainer`.
  - Synchronize states: Both the normal buttons in Farm group and the mini buttons in `_miniContainer` stay in sync with `_cooldownManager`. Clicking either or pressing F1/F2 initiates the cooldown.

### Rationale
- Completely hides scrolling containers, status bar, and tab bars to guarantee a true ultra-compact bar (105px total window height including 38px title bar and 48px button row).
- Users can place this mini bar at the top/bottom corner of their screen and continue farming without window obstruction.
- Window dragging remains functional via `_headerPanel` mouse events.

### Alternatives Considered
- *Hiding individual group cards inside `_scrollPanel`*: The scroll panel margins, auto-scroll bars, and flow layout introduce padding quirks and potential vertical scrolling at small heights. A dedicated non-scrolling mini panel is guaranteed to be pixel-perfect.
