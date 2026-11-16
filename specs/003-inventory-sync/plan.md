# Implementation Plan: Smart Inventory Management, Production OwO Parser & Stable Dropdowns

**Branch**: `003-inventory-sync` | **Date**: 2026-11-16 | **Spec**: [spec.md](./spec.md)

**Input**: User technical solution for C# WinForms .NET 8.0:
1. Fix `WS_EX_NOACTIVATE` ComboBox dropdown collapse via `WM_MOUSEACTIVATE` interception in `WndProc`.
2. Production-accurate Regex clipboard parser for `owow` with named groups (`id`, `rarity`, `name`, `quality`).
3. Multi-page upsert in `inventory.json` by weapon ID with Clear Inventory button.
4. Tier-ranked & formatted weapon display (`[MYTHIC] Name (Quality%) - ID`) with clean ID equip dispatch.

---

## Summary

Extend the OwO Stream Deck application with a robust inventory system and stable desktop interaction architecture:
- Override `WndProc` in `MainForm.cs` to handle `WM_MOUSEACTIVATE (0x0021)`: selectively return `MA_ACTIVATE (1)` for ComboBox/TextBox controls to allow stable dropdown expansion and text input, while returning `MA_NOACTIVATE (3)` for command buttons to preserve Discord focus.
- Upgrade `InventoryService.cs` with the production-accurate named-group Regex for OwO weapon output:
  `(?<id>[A-Z0-9]+)\s+<:(?<rarity>[a-z]+):\d+>(?:<:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*\s+(?<quality>[\d.]+%)`
- Implement multi-page upsert keyed on uppercase weapon ID, supporting incremental additions across multiple inventory pages without data loss.
- Add a "🗑️ Xóa Kho" (Clear Inventory) button on the Team Manager tab with confirmation.
- Format weapon ComboBox items as `[{RARITY}] {Name} ({Quality}) - {Id}`, sorted by rarity rank (`fabled` > `legendary` > `mythic` > `epic` > `rare` > `uncommon` > `common`) and quality percentage descending.
- Update `TeamService.SanitizeWeaponId` to cleanly isolate the 6-character ID for `owo equip <id> <pet>`.

---

## Technical Context

**Language/Version**: C# 12.0 / .NET 8.0 (`net8.0-windows`)

**Primary Dependencies**:
- Windows Forms Framework (`<UseWindowsForms>true</UseWindowsForms>`)
- `System.Text.Json` (Inventory serialization and deserialization)
- `System.Text.RegularExpressions` (Discord message parsing)
- `user32.dll` P/Invoke (`WindowFromPoint`, `SetForegroundWindow`, `SendMessage`, `ReleaseCapture`)

**Storage**: Local JSON file `inventory.json` alongside `commands.json` and `teams.json`.

**Testing**: Verification scenarios in `quickstart.md` covering dropdown stability, multi-page parsing, weapon sorting, clear inventory, and battle count tracking.

**Target Platform**: Windows 10 (Build 19041+) and Windows 11 64-bit

**Constraints**:
- Must NOT freeze the UI thread while awaiting user confirmation (`TaskCompletionSource`).
- Must NOT collapse ComboBox dropdowns when clicked under `WS_EX_NOACTIVATE`.
- Must NOT steal focus from Discord when command buttons are clicked.
- Must preserve cumulative pet battle statistics across fresh synchronizations.

---

## Constitution Check

| Gate / Principle | Status | Evaluation |
|---|---|---|
| Safety & Asset Protection | PASS | Destructive commands (`owosell all`, `owosac all`) remain gated by pre-check and confirmation dialog with cancellation. |
| Non-Invasive Extensibility | PASS | Selective `WM_MOUSEACTIVATE` activation strictly limits focus changes to user input fields without token usage or bot injection. |
| Data Integrity | PASS | Multi-page upsert merges weapons by ID without wiping prior pages; animal synchronization preserves `battle_count`. |

---

## Project Structure

### Documentation (this feature)

```text
specs/003-inventory-sync/
├── spec.md              # Feature specification
├── plan.md              # This implementation plan
├── research.md          # Technical research & Windows API decisions
├── data-model.md        # Entities, weapon ranking, and JSON schemas
├── quickstart.md        # Step-by-step verification scenarios
├── contracts/           # Data & UI contracts
│   ├── inventory-schema.json
│   ├── default-inventory.json
│   └── sync-overlay-contract.md
└── checklists/
    └── requirements.md  # Quality validation checklist
```

### Source Code (repository updates)

```text
src/
└── OwOStreamDeck/
    ├── MainForm.cs                      # WndProc WM_MOUSEACTIVATE selective activation
    ├── Models/
    │   ├── CommandItem.cs               # PreCheckCommand property
    │   └── InventoryModels.cs           # WeaponItem (Rarity, Quality, RarityRank, DisplayText), PetItem, InventoryData
    ├── Services/
    │   ├── InventoryService.cs          # Named-group Regex parser, multi-page upsert, clear inventory
    │   └── TeamService.cs               # SanitizeWeaponId extracting ID from formatted text
    ├── UI/
    │   ├── StreamDeckControl.cs         # PreCheck dispatch & battle event hooks
    │   ├── TeamManagerControl.cs        # Sorted ComboBoxes, manual sync, and Clear Inventory button
    │   └── SyncConfirmationOverlay.cs   # TaskCompletionSource async confirmation overlay
    ├── commands.json                    # Updated preCheckCommand values
    ├── teams.json
    └── inventory.json                   # Multi-page persistent armory database
```
