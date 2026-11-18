# Implementation Plan: Full Zoo Recognition & Active Battle Team Sync

**Branch**: `004-active-team-sync` | **Date**: 2026-11-17 | **Spec**: [specs/004-active-team-sync/spec.md](file:///d:/Downloads/owoUI/specs/004-active-team-sync/spec.md)

**Input**: Feature specification from `specs/004-active-team-sync/spec.md`

## Summary
Upgrade `InventoryService.cs` to capture full zoo data (including 0-count pets, Gem tier with animated emotes `<a:gem:...>`, `<a:...>`, and filtering out `question`), parse live battle teams from Discord `owot` responses into an `ActiveTeamConfig` entity, and enhance `TeamManagerControl.cs` with auto-populating slot cards, per-slot `✕` quick-remove buttons, and automated sequential full-team clearance spaced by safe delays.

---

## Technical Context

**Language/Version**: C# 12.0, .NET 8.0 WinForms (`net8.0-windows`)

**Primary Dependencies**: `System.Text.Json`, `System.Text.RegularExpressions`, `System.Windows.Forms`

**Storage**: Local JSON files (`inventory.json`, `teams.json`, `commands.json`)

**Testing**: Manual validation via [quickstart.md](file:///d:/Downloads/owoUI/specs/004-active-team-sync/quickstart.md) (Automated unit tests skipped per project practice)

**Target Platform**: Windows 10/11 Desktop 64-bit

**Project Type**: Desktop Windows Forms Application (OwO Stream Deck)

**Performance Goals**: Clipboard sync parsing < 100ms; UI auto-population instantaneous (< 50ms)

**Constraints**: Discord anti-flood limit (2500ms safe pause between sequential deployment/removal steps); no external web network dependencies during runtime

**Scale/Scope**: Up to 3 active battle slots, dozens of pet species, single desktop form

---

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / Rule | Compliance Status | Details |
|------------------|-------------------|---------|
| Simplicity & YAGNI | PASS | Direct regex parsing and WinForms event routing without heavy frameworks |
| Local File Autonomy | PASS | All storage persists cleanly to `inventory.json` with thread-safe file locks |
| User Safety & Anti-Flood | PASS | Strict adherence to 2500ms command intervals for multi-command sequences |
| Discord Focus Integrity | PASS | Uses Win32 P/Invoke (`SendMessage`/`PostMessage`) to dispatch text without window stealing |

---

## Project Structure

### Documentation (this feature)
```text
specs/004-active-team-sync/
├── plan.md              # Implementation plan (this file)
├── research.md          # Technical research & regex design
├── data-model.md        # Data models for ActiveTeam and PetItem
├── quickstart.md        # End-to-end validation scenarios
├── contracts/           # Parser & schema contracts
│   ├── inventory-schema.json
│   └── team-sync-contract.md
├── checklists/
│   └── requirements.md  # Spec quality validation
└── tasks.md             # Implementation tasks (/speckit-tasks output)
```

### Source Code
```text
src/OwOStreamDeck/
├── Models/
│   └── InventoryModels.cs     # PetItem (Rarity, RarityRank), ActiveTeamConfig, TeamSlotInfo
├── Services/
│   ├── InventoryService.cs    # Enhanced owozoo parser, owot team parser, ActiveTeamSynced event
│   └── TeamService.cs         # BuildDeploymentQueue, BuildClearTeamQueue
└── UI/
    ├── TeamManagerControl.cs  # Per-slot '✕' quick-remove buttons, ActiveTeam auto-populate
    └── StreamDeckControl.cs   # Quick inspection triggers
```

---

## Phase 0: Outline & Research
*Completed in [research.md](file:///d:/Downloads/owoUI/specs/004-active-team-sync/research.md)*
- **Resolved**: Support for animated Discord emotes `<a:name:id>` via `^<a?:(?<rarity>[a-z]+):\d+>` line headers and `(?::(?<name>[a-z0-9_]+):|<a?:(?<name>[a-z0-9_]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)`.
- **Resolved**: Keeping `count >= 0` while excluding `"question"` and `"?"`.
- **Resolved**: Rarity hierarchy: `gem` (8) > `fabled` (7) > `legendary` (6) > `mythic` (5) > `epic` (4) > `rare` (3) > `uncommon` (2) > `common` (1).
- **Resolved**: `owot` detection via `'s team` / `'s Team` and extracting up to 3 slots with animals and optional weapon IDs.

---

## Phase 1: Design & Contracts
*Completed in [data-model.md](file:///d:/Downloads/owoUI/specs/004-active-team-sync/data-model.md), [team-sync-contract.md](file:///d:/Downloads/owoUI/specs/004-active-team-sync/contracts/team-sync-contract.md), and [quickstart.md](file:///d:/Downloads/owoUI/specs/004-active-team-sync/quickstart.md)*
- **Data Model**: Updated `InventoryData` with `ActiveTeamConfig? ActiveTeam` and `PetItem` with `string? Rarity` and `int RarityRank`.
- **Contracts**: Defined JSON schema for `inventory.json` and regex grammar for `owozoo` & `owot`.
- **Quickstart**: Documented 4 validation scenarios covering zero-count pets, gem rarity, team sync auto-fill, per-slot quick remove, and full team clear.
