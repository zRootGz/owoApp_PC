# Data Model: Team Manager (002-team-manager)

This document defines the persistent schemas, runtime models, validation constraints, and state transitions for the Team Manager feature.

---

## 1. Persistent Models (`teams.json`)

### `TeamConfig`
The root configuration object in `teams.json`.

| Field | Type | Required | Description |
|---|---|---|---|
| `active_preset_id` | `string?` | No | ID of the last selected or currently active preset |
| `presets` | `List<TeamPreset>` | Yes | Collection of saved team presets |

---

### `TeamPreset`
Represents an individual team configuration preset.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | `string` | Yes | Unique identifier (e.g., "preset_default", "preset_boss_1") |
| `name` | `string` | Yes | Human-readable preset name (e.g., "Team Chính", "Team Quest") |
| `slots` | `List<TeamSlot>` | Yes | Array of exactly 3 team slots |

---

### `TeamSlot`
Represents a single position in the 3-member battle team.

| Field | Type | Required | Description |
|---|---|---|---|
| `slot_number` | `int` | Yes | Slot position: `1`, `2`, or `3` |
| `role` | `string` | Yes | Fixed role description: `"Tanker"`, `"Damage"`, `"Support"` |
| `animal_name` | `string` | Yes | Pet identifier (e.g., "cow", "wolf", "cat") |
| `weapon_id` | `string?` | No | Weapon ID (e.g., "1024", "sword1"), can be empty |

---

## 2. Runtime Execution Models

### `DeployCommandStep`
Represents a queued step during the team deployment sequence.

```csharp
public record DeployCommandStep(string CommandText, string Description);
```

### `DeploymentState`
Tracks runtime status during an active multi-command deployment.

| Property | Type | Description |
|---|---|---|
| `IsDeploying` | `bool` | True while commands and pauses are actively running |
| `CurrentStep` | `int` | Current command index (1-based) |
| `TotalSteps` | `int` | Total number of commands in this deployment queue |
| `Cts` | `CancellationTokenSource?` | Token source used to abort deployment |

---

## 3. State Machine Diagrams

### Team Deployment State Machine

```mermaid
stateDiagram-v2
    [*] --> Idle

    state Idle {
        [*] --> Ready
        Ready : Inputs Editable
        Ready : Button Text = "🚀 Trang bị toàn bộ Team"
        Ready : Button Enabled = true
    }

    state Validating {
        CheckSlots : Check at least 1 animal name is non-empty
        BuildQueue : Build list of owot add & owo equip commands
    }

    state Deploying {
        SendCmd : Inject command into Discord via Clipboard
        Waiting : Wait 1.5s (Task.Delay)
        UpdateProgress : Button Text = "Đang trang bị (k/N)..."
    }

    Idle --> Validating : Click "Deploy Team"
    Validating --> Idle : Validation Failed (Empty slots / Discord not found)
    Validating --> Deploying : Validation Succeeded

    Deploying --> SendCmd : Step 1
    SendCmd --> Waiting : Command Sent
    Waiting --> SendCmd : Next Step after 1.5s
    Waiting --> Idle : All Steps Complete
    Deploying --> Idle : "Reset All" Clicked (CTS.Cancel)
```

---

## 4. Validation Rules

1. **`animal_name`**:
   - Trimmed of leading/trailing spaces.
   - Newline characters (`\r`, `\n`) and tab characters (`\t`) are strictly removed.
2. **`weapon_id`**:
   - Optional.
   - Leading `#` symbol and spaces are stripped (e.g., `#12345` -> `12345`).
3. **`preset.name`**:
   - Must not be empty or consist only of whitespace.
   - Maximum length: 50 characters.
4. **Slot Count**:
   - Each preset must contain exactly 3 slots (Slot 1: Tanker, Slot 2: Damage, Slot 3: Support).
