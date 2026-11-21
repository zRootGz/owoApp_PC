# Data Model: Hands-Free Quality of Life (v1.2.0)

**Feature**: Hands-Free Quality of Life  
**Spec**: [specs/006-hands-free-qol/spec.md](file:///d:/Downloads/owoUI/specs/006-hands-free-qol/spec.md)  
**Date**: 2026-11-22

---

## 1. Entities & State Definitions

### 1.1 GlobalHotkeyDefinition
Represents a system-wide hotkey registered through Win32 `RegisterHotKey`.

| Field | Type | Description |
|---|---|---|
| `Id` | `int` | Unique identifier (e.g. `1` for F1, `2` for F2) |
| `Key` | `Keys` / `uint` | Virtual key code (`VK_F1 = 0x70`, `VK_F2 = 0x71`) |
| `Modifiers` | `uint` | Modifier keys (`MOD_NONE = 0x0000`) |
| `TargetCommandId` | `string` | Target command ID (`"combo_hb"`, `"pray"`) |
| `DisplayHint` | `string` | Visual suffix on button label (`"[F1]"`, `"[F2]"`) |

### 1.2 AudioCueState
Encapsulates audio notification behavior for cooldown completions.

| Field | Type | Description |
|---|---|---|
| `IsEnabled` | `bool` | Current audio toggle state (Default: `true`) |
| `EligibleCommandIds` | `HashSet<string>` | Whitelist of command IDs that trigger audio (`{"combo_hb", "pray"}`) |
| `SoundAction` | `Action` | Playback routine (`System.Media.SystemSounds.Asterisk.Play`) |

### 1.3 WindowLayoutState
Represents the visual layout and size configuration of `MainForm`.

| Field | Type | Description |
|---|---|---|
| `IsMiniMode` | `bool` | Whether Mini Mode is currently active |
| `NormalSize` | `Size` | Normal dimensions (Default: `360 x 540`, Min: `360 x 480`) |
| `MiniSize` | `Size` | Compact dimensions (Fixed: `360 x 105`) |
| `ActiveTab` | `AppTab` | Previous tab before entering mini mode |

---

## 2. State Transition Diagrams

### 2.1 Hotkey & Cooldown State Machine

```mermaid
stateDiagram-v2
    [*] --> Idle: Application Start

    Idle --> CooldownActive: Hotkey F1/F2 Pressed OR UI Button Clicked
    note right of Idle
      CooldownManager.IsInCooldown(id) == false
      Dispatch command to Discord
      Start countdown loop
    end note

    CooldownActive --> CooldownActive: Hotkey Pressed (Ignored / Suppressed)
    note right of CooldownActive
      CooldownManager.IsInCooldown(id) == true
      Zero action dispatched
    end note

    CooldownActive --> Idle: RemainingSeconds == 0
    note left of Idle
      Fire CooldownCompleted(id)
      If audio enabled & eligible:
        SystemSounds.Asterisk.Play()
      Restore button to Idle
    end note

    CooldownActive --> Idle: Reset All Clicked
    note right of Idle
      Cancel token
      Reset state without audio chime
    end note
```

### 2.2 View Mode Layout Transitions

```mermaid
stateDiagram-v2
    [*] --> NormalMode: Launch App (360x540)

    NormalMode --> MiniMode: Click Mini Toggle [🗕]
    note right of MiniMode
      Save normal Size
      Hide TabBar & StatusBar
      Set StreamDeckControl.SetMiniMode(true)
      Set Size = (360, 105)
      Update Toggle Icon to [🗖]
    end note

    MiniMode --> NormalMode: Click Restore Toggle [🗖]
    note left of NormalMode
      Set StreamDeckControl.SetMiniMode(false)
      Show TabBar & StatusBar
      Set Size = NormalSize
      Update Toggle Icon to [🗕]
    end note
```
