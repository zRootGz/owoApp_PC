# Implementation Plan: Hands-Free Quality of Life (v1.2.0)

**Branch**: `006-hands-free-qol` | **Date**: 2026-11-22 | **Spec**: [specs/006-hands-free-qol/spec.md](file:///d:/Downloads/owoUI/specs/006-hands-free-qol/spec.md)

**Input**: Feature specification from `/specs/006-hands-free-qol/spec.md`

## Summary

Upgrade OwO Stream Deck to version v1.2.0 with a trio of "Hands-Free Quality of Life" features designed for Discord Dark Mode:
1. **Global Hotkeys**: Native Win32 `RegisterHotKey` for `F1` (Combo Hunt+Battle) and `F2` (Pray), intercepted via `WndProc` in `MainForm.cs`, suppressed safely during active cooldowns, and unregistered on close.
2. **Cooldown Audio Cue**: Built-in Windows `System.Media.SystemSounds.Asterisk` notification when Combo or Pray countdown completes (reaches 0), controllable via a title bar speaker toggle (`🔊` / `🔇`).
3. **Mini Mode (Compact View)**: Window shrinkage to a 105px ultra-compact bar hiding tabs and secondary groups, presenting two primary horizontal buttons side-by-side with full countdown mirroring.

## Technical Context

**Language/Version**: C# 12 / .NET 8.0 Windows Desktop (`net8.0-windows`)  
**Primary Dependencies**: Windows Forms (`System.Windows.Forms`), Win32 P/Invoke (`user32.dll`), `System.Media`  
**Storage**: JSON configuration (`commands.json`, `inventory.json`)  
**Testing**: CLI Smoke Test (`OwOStreamDeck.exe --test`), Manual Verification Scenarios  
**Target Platform**: Windows 10 (1809+) & Windows 11  
**Project Type**: Desktop Application (Windows Forms GUI)  
**Performance Goals**: Hotkey response < 50ms, Audio playback < 100ms, Mini mode layout switch < 20ms  
**Constraints**: Zero external audio assets (`.wav`), Zero unmanaged resource leaks, Discord Dark Theme consistency  
**Scale/Scope**: 3 core components (`MainForm.cs`, `StreamDeckControl.cs`, `CooldownManager.cs`) + configuration update (`commands.json`)

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Gate | Status | Notes |
|---|---|---|
| Native Framework Standards | **PASS** | Uses standard Win32 P/Invoke patterns and built-in .NET `SystemSounds` |
| Safety & Lifecycle | **PASS** | Unregisters hotkeys on `OnFormClosed`; suppresses hotkeys during active cooldowns |
| Non-Breaking Architecture | **PASS** | Existing command queues, Discord IPC, and cooldown mechanisms preserved 100% |
| Dark Mode Palette Compliance | **PASS** | Uses Discord Dark Theme palette (#313338, #2B2D31, #1E1F22, #5865F2, #DA373C) |

## Project Structure

### Documentation (this feature)

```text
specs/006-hands-free-qol/
├── plan.md              # This file (/speckit-plan output)
├── research.md          # Phase 0 output (/speckit-plan output)
├── data-model.md        # Phase 1 output (/speckit-plan output)
├── quickstart.md        # Phase 1 output (/speckit-plan output)
├── contracts/           # Phase 1 output (/speckit-plan output)
│   ├── hotkey-contract.md
│   ├── audio-contract.md
│   └── viewmode-contract.md
└── tasks.md             # Phase 2 output (/speckit-tasks output)
```

### Source Code (affected components)

```text
src/OwOStreamDeck/
├── commands.json               # Update button labels with [F1] and [F2] cues
├── MainForm.cs                 # Win32 RegisterHotKey, WndProc, Audio & Mini Mode header buttons, resize logic
├── Services/
│   └── CooldownManager.cs      # Add CooldownCompleted event, fire on 0s
└── UI/
    └── StreamDeckControl.cs    # Add TriggerCommandById, Mini Mode dual-button container & toggle
```

**Structure Decision**:
Maintain all changes directly within `src/OwOStreamDeck` in accordance with existing modular UI and Service architecture.

## Complexity Tracking

*No violations identified. No complex patterns or external dependencies required.*
