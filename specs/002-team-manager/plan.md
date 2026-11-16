# Implementation Plan: Team Manager (002-team-manager)

**Branch**: `002-team-manager` | **Date**: 2026-11-16 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/002-team-manager/spec.md` and user technical solution for C# WinForms .NET 8.0.

---

## Summary

Extend the existing OwO Stream Deck Windows desktop application by adding a second tab/panel called "Quản lý Team" (Team Manager). 

Key architectural components include:
- A custom Tab Navigation bar (`🎮 Lệnh Nhanh` and `👥 Quản lý Team`) below the main header bar, toggling between `StreamDeckControl` and `TeamManagerControl` via `Visible` and `BringToFront()` to preserve running cooldowns and typed data.
- Explicit Win32 foreground activation (`SetForegroundWindow(Handle)`) triggered on `MouseDown`/`Enter` on input textboxes to seamlessly resolve the `WS_EX_NOACTIVATE` typing conflict, with automatic return of focus to Discord upon command dispatch.
- A 3-slot builder (Tanker, Damage, Support) with an asynchronous deployment engine (`async/await`, `CancellationTokenSource`, `Task.Delay(1500)`) sequentially executing `owot add` and `owo equip` commands with 1.5-second pauses.
- Team presets persistence in `teams.json` using `System.Text.Json`, supporting quick selection and auto-filling via ComboBox.
- Quick inspection buttons (`owot`, `owow`, `owozoo`) integrated with the existing `CooldownManager`.
- Cohesive Discord Dark Mode styling matching the existing overlay.

---

## Technical Context

**Language/Version**: C# 12.0 / .NET 8.0 (`net8.0-windows`)

**Primary Dependencies**:
- Windows Forms Framework (`<UseWindowsForms>true</UseWindowsForms>`)
- `System.Text.Json` (Preset serialization/deserialization)
- `user32.dll` P/Invoke (`SetForegroundWindow`, `SendMessage`, `ReleaseCapture`)

**Storage**: Local JSON file `teams.json` alongside `commands.json` in the application base directory.

**Testing**: Verification scenarios in `quickstart.md` covering tab switching, focus typing, 1.5s deploy sequence, and preset persistence.

**Target Platform**: Windows 10 (Build 19041+) and Windows 11 64-bit

**Project Type**: Desktop UI Component Extension (Windows Forms Controls)

**Performance Goals**:
- Tab switching latency < 20ms.
- Preset load & field populating < 50ms.
- Steady 1.5s inter-command interval during deployment (±50ms).

**Constraints**:
- Must NOT disable `WS_EX_NOACTIVATE` globally (which would break focus preservation when clicking Stream Deck buttons).
- Must NOT cause Discord command flood warnings during deployment (enforce 1500ms delay).
- Must cleanly abort deployment if Discord is disconnected or "Reset All" is pressed.

---

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Gate / Principle | Status | Evaluation |
|---|---|---|
| Modularity & Reusability | PASS | Reuses existing `DiscordService`, `InputService`, and `CooldownManager`. Separates Team logic into `TeamService.cs` and `TeamManagerControl.cs`. |
| Focus Isolation | PASS | Solves `WS_EX_NOACTIVATE` typing conflict via selective activation on textbox click without affecting command button clicks. |
| Simplicity & YAGNI | PASS | Uses clean UserControl panel toggling instead of heavy external UI libraries. |

---

## Project Structure

### Documentation (this feature)

```text
specs/002-team-manager/
├── spec.md              # Feature specification
├── plan.md              # This file (/speckit-plan output)
├── research.md          # Phase 0 research (/speckit-plan output)
├── data-model.md        # Phase 1 data models & state diagrams (/speckit-plan output)
├── quickstart.md        # Phase 1 verification guide (/speckit-plan output)
├── contracts/           # Phase 1 interface contracts (/speckit-plan output)
│   ├── teams-schema.json
│   ├── default-teams.json
│   └── team-ui-contract.md
└── checklists/
    └── requirements.md  # Quality validation checklist
```

### Source Code (repository updates)

```text
src/
└── OwOStreamDeck/
    ├── OwOStreamDeck.csproj
    ├── Program.cs
    ├── MainForm.cs                      # Updated with custom Tab Bar and panel swapping
    ├── Models/
    │   ├── CommandConfig.cs
    │   ├── CommandGroup.cs
    │   ├── CommandItem.cs
    │   ├── SequenceStep.cs
    │   ├── TeamSlot.cs                  # New model
    │   ├── TeamPreset.cs                # New model
    │   └── TeamConfig.cs                # New model
    ├── Services/
    │   ├── ConfigService.cs
    │   ├── DiscordService.cs
    │   ├── InputService.cs
    │   ├── CooldownManager.cs
    │   └── TeamService.cs               # New service for teams.json & deployment queue
    ├── UI/
    │   ├── DarkTheme.cs                 # Updated with tab colors and textbox styles
    │   ├── StreamDeckControl.cs         # Extracted Stream Deck panel
    │   └── TeamManagerControl.cs        # New Team Manager user control
    ├── commands.json
    └── teams.json                       # New preset configuration file
```

---

## Complexity Tracking

*No constitutional violations identified. Design adheres strictly to modularity and focus-safety principles.*
