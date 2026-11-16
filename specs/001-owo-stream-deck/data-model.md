# Data Model: OwO Stream Deck

This document defines the data structures, configuration models, runtime states, and state transitions for OwO Stream Deck.

---

## 1. Configuration Entities (Persistent in `commands.json`)

### `CommandConfig`
The top-level configuration object stored in and read from `commands.json`.

| Field | Type | Required | Description |
|---|---|---|---|
| `app_title` | `string` | No | Window title (default: "OwO Stream Deck") |
| `discord_process_name` | `string` | No | Process name to target (default: "Discord") |
| `groups` | `List<CommandGroup>` | Yes | Ordered collection of command categories |

---

### `CommandGroup`
Represents a visual categorization section of buttons (e.g. Farm chính, Quản lý & Kho đồ, Tiện ích nhanh).

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | `string` | Yes | Unique identifier (e.g., "farm", "management", "utility") |
| `title` | `string` | Yes | Visual display header (e.g., "🌾 Nhóm Farm chính") |
| `display_order` | `int` | Yes | Ordering sequence index (1, 2, 3...) |
| `commands` | `List<CommandItem>` | Yes | List of buttons contained in this category |

---

### `CommandItem`
Represents a single executable button on the Stream Deck.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | `string` | Yes | Unique identifier (e.g., "hunt", "battle", "combo_hb") |
| `label` | `string` | Yes | Base button label text (e.g., "Hunt", "Combo H+B") |
| `command_text` | `string` | No | Command string to send (e.g., "owoh"). Null if multi-step sequence |
| `cooldown_seconds` | `int` | Yes | Cooldown duration in seconds (must be >= 0) |
| `is_primary` | `bool` | No | Visual highlight flag (renders as Blurple `#5865F2` instead of Gray `#383A40`) |
| `sequence` | `List<SequenceStep>` | No | Optional ordered steps for combo actions (null for single commands) |

---

### `SequenceStep`
Represents an individual step in a composite multi-command sequence (such as Combo Hunt+Battle).

| Field | Type | Required | Description |
|---|---|---|---|
| `command_text` | `string` | Yes | The command string to send for this step (e.g., "owoh") |
| `delay_after_ms` | `int` | Yes | Wait duration in milliseconds before next step (e.g., 1200) |

---

## 2. Runtime Entities (In-Memory State)

### `ButtonRuntimeContext`
Encapsulates the runtime state, UI control references, and cancellation token for an active button.

```csharp
public class ButtonRuntimeContext
{
    public CommandItem Model { get; init; }
    public Button Control { get; init; }
    public CancellationTokenSource? ActiveCts { get; set; }
    public int RemainingSeconds { get; set; }
    public bool IsInCooldown => RemainingSeconds > 0;
}
```

### `DiscordConnectionState`
Represents the discovery state of the Discord client on the host system.

| Property | Type | Description |
|---|---|---|
| `IsFound` | `bool` | True if a running Discord process with a valid window is detected |
| `WindowHandle` | `IntPtr` | Win32 `HWND` of the main Discord window |
| `ProcessId` | `int` | OS Process ID of the detected Discord instance |
| `StatusMessage` | `string` | Localized text displayed in the bottom status label |

---

## 3. State Transitions

### Button State Machine

```mermaid
stateDiagram-v2
    [*] --> Idle : Application Start / Loaded

    state Idle {
        [*] --> Ready
        Ready : Clickable
        Ready : Color = #5865F2 (Primary) or #383A40 (Standard)
        Ready : Text = Model.Label
    }

    state Executing {
        Dispatching : Injecting Clipboard & SendKeys
        WaitingDelay : Delay (e.g. 1.2s for Combo)
    }

    state CoolingDown {
        Locked : Disabled (Enabled = false)
        Locked : Color = #1E1F22, Text = #949BA4
        CountingDown : Text = Label (Xs)
        CountingDown : Decrement every 1s
    }

    Idle --> Executing : User Click
    Executing --> CoolingDown : Commands Sent
    CoolingDown --> CountingDown : Tick (every 1s)
    CountingDown --> Idle : RemainingSeconds == 0
    CoolingDown --> Idle : "Reset All Cooldowns" Clicked (CTS.Cancel)
    Executing --> Idle : CTS.Cancel triggered during delay
```

---

## 4. Validation Rules

1. **`cooldown_seconds`**: Must be an integer `>= 0`. Default is 5s if omitted.
2. **`command_text` vs `sequence`**: A `CommandItem` must provide either a non-empty `command_text` OR a non-empty `sequence` with at least 1 step.
3. **`delay_after_ms`**: In composite sequences, `delay_after_ms` must be `>= 0`. (Default combo delay is `1200ms`).
4. **Duplicate IDs**: All `CommandItem.id` and `CommandGroup.id` values within `commands.json` must be unique.
