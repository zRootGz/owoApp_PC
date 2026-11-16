# Implementation Plan: OwO Stream Deck

**Branch**: `001-owo-stream-deck` | **Date**: 2026-11-16 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-owo-stream-deck/spec.md` and user technical guidance for C# .NET 8.0 Windows Forms.

---

## Summary

Build a high-performance Windows desktop UI overlay ("OwO Stream Deck") using C# and Windows Forms on .NET 8.0. The application acts as a floating stream-deck dashboard allowing users to execute OwO bot commands on Discord with one click. 

Key technical mechanisms include:
- A non-activating always-on-top window (`TopMost = true`, `WS_EX_NOACTIVATE = 0x08000000`) preventing keyboard focus disruption.
- Process and window discovery (`user32.dll` P/Invoke) targeting Discord and protecting against unintentional key emissions into other apps.
- Unikey/EVKey-safe text transmission utilizing atomic Windows Clipboard pasting (`Ctrl+V`) followed by Enter with small random delays (30ms - 80ms).
- Modern asynchronous cooldown and sequence management (`async/await`, `CancellationTokenSource`, `Task.Delay`) supporting independent timers and instant global cancellation.
- Decoupled configuration via `commands.json` parsed dynamically with `System.Text.Json` into a Discord Dark Themed interface.

---

## Technical Context

**Language/Version**: C# 12.0 / .NET 8.0 (`net8.0-windows`)

**Primary Dependencies**:
- Windows Forms Framework (`<UseWindowsForms>true</UseWindowsForms>`)
- `System.Text.Json` (High-performance JSON serialization)
- Win32 User32 APIs via P/Invoke (`FindWindow`, `SetForegroundWindow`, `ReleaseCapture`, `SendMessage`)

**Storage**: Local JSON file (`commands.json`) alongside the executable for button and group definitions.

**Testing**: xUnit or MSTest (`net8.0`) for unit testing configuration deserialization and cooldown state logic.

**Target Platform**: Windows 10 (Build 19041+) and Windows 11 (64-bit)

**Project Type**: Desktop Application (Windows Forms Executable)

**Performance Goals**:
- UI startup latency < 500ms.
- Input dispatch execution < 50ms.
- Memory footprint < 30MB RAM.
- 0% CPU consumption while idle in background.

**Constraints**:
- Must NOT use Discord API tokens or hook private Discord memory (safe client-side input overlay).
- Must NOT steal keyboard focus from Discord when clicking buttons (`WS_EX_NOACTIVATE`).
- Must NOT suffer character distortion when Vietnamese IME (Unikey Telex/VNI) is running.

**Scale/Scope**: Single lightweight desktop client application with 3 default groups, 15 buttons, and extensible configuration.

---

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Gate / Principle | Status | Evaluation |
|---|---|---|
| Library / Modularity | PASS | Core logic (Config, Discord detection, Cooldowns, Input injection) partitioned into decoupled services. |
| Testability | PASS | Service classes are designed to be tested independently from the UI form. |
| Simplicity & YAGNI | PASS | Uses native WinForms with zero heavy external runtime dependencies (no Electron, no Chromium webview). |
| Observability | PASS | Status label on bottom bar reports Discord connection state, dispatch events, and error alerts. |

---

## Project Structure

### Documentation (this feature)

```text
specs/001-owo-stream-deck/
├── spec.md              # Feature specification
├── plan.md              # This file (/speckit-plan output)
├── research.md          # Phase 0 research (/speckit-plan output)
├── data-model.md        # Phase 1 data models & state diagrams (/speckit-plan output)
├── quickstart.md        # Phase 1 verification guide (/speckit-plan output)
├── contracts/           # Phase 1 interface contracts (/speckit-plan output)
│   ├── commands-schema.json
│   ├── default-commands.json
│   └── ui-contract.md
└── checklists/
    └── requirements.md  # Quality validation checklist
```

### Source Code (repository layout)

```text
src/
└── OwOStreamDeck/
    ├── OwOStreamDeck.csproj
    ├── Program.cs
    ├── MainForm.cs
    ├── MainForm.Designer.cs
    ├── Models/
    │   ├── CommandConfig.cs
    │   ├── CommandGroup.cs
    │   ├── CommandItem.cs
    │   └── SequenceStep.cs
    ├── Services/
    │   ├── ConfigService.cs
    │   ├── DiscordService.cs
    │   ├── InputService.cs
    │   └── CooldownManager.cs
    ├── UI/
    │   ├── DarkTheme.cs
    │   └── ControlExtensions.cs
    └── commands.json

tests/
└── OwOStreamDeck.Tests/
    ├── OwOStreamDeck.Tests.csproj
    ├── ConfigServiceTests.cs
    └── CooldownManagerTests.cs
```

**Structure Decision**: Standard .NET desktop solution structure with `src/OwOStreamDeck` containing the Windows Forms executable and `tests/OwOStreamDeck.Tests` containing unit test verification for services and configuration schemas.

---

## Complexity Tracking

*No constitutional violations identified. Design adheres strictly to simplicity, safety, and performance principles.*
