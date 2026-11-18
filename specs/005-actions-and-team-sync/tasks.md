# Tasks: Quick Actions Optimization, Command Expansions, and Realistic Team Sync

**Input**: Design documents from `specs/005-actions-and-team-sync/`  
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`  
**Tests**: Automated unit tests are omitted per user request; verification is performed via `--test` CLI verification and `quickstart.md` scenarios.  
**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.  

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3, US4, US5)
- Exact file paths included in all descriptions

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Verify and adapt configuration and data models for new command groups and team state.

- [x] T001 Ensure `CommandItem`, `CommandGroup`, and `CommandConfig` models cleanly handle null `PreCheckCommand` and JSON serialization in `src/OwOStreamDeck/Models/CommandItem.cs`
- [x] T002 [P] Verify `InventoryModels.cs` models (`ActiveTeamConfig`, `TeamSlotInfo`, and `PetItem.RarityRank`) support slot persistence in `src/OwOStreamDeck/Models/InventoryModels.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core configuration loader and migration methods required by user stories.

**⚠️ CRITICAL**: Must complete before user story implementation.

- [x] T003 Implement non-destructive group merging in `ConfigService.LoadConfig()` to append missing default groups ("Huntbot (Autohunt)" and "Minigames") to existing user `commands.json` in `src/OwOStreamDeck/Services/ConfigService.cs`
- [x] T004 Update `ConfigService.CreateDefaultConfig()` to define "Huntbot (Autohunt)" and "Minigames" groups, clear `PreCheckCommand = null` on all default actions, and update `src/OwOStreamDeck/commands.json`

**Checkpoint**: Foundation ready - command configuration supports immediate execution and new groups.

---

## Phase 3: User Story 1 - Instant Execution for Quick Actions (Priority: P1) 🎯 MVP

**Goal**: Remove `SyncConfirmationOverlay` and ensure clicking Sell All, Sacrifice All, Open Lootbox, and Open Weapon Crate sends commands immediately to Discord.

**Independent Test**: Click "Sell All" (`owosell all`); verify the command is sent directly to Discord and starts cooldown without showing any confirmation overlay.

- [x] T005 [US1] Remove pre-action check interception for quick farming actions and ensure direct dispatch via `_cooldownManager.TriggerCommandAsync` when `PreCheckCommand` is null in `src/OwOStreamDeck/UI/StreamDeckControl.cs`
- [x] T006 [US1] Explicitly set `preCheckCommand: null` for `sell_all`, `sac_all`, `open_lootbox`, and `open_crate` in `src/OwOStreamDeck/commands.json`

**Checkpoint**: User Story 1 (MVP) is fully functional. Quick farming buttons execute immediately.

---

## Phase 4: User Story 2 - Realistic Active Battle Team Sync & Full Zoo Support (Priority: P1)

**Goal**: Parse realistic multi-line `owot` Discord copy text with `[1]`, `[2]`, `[3]` and weapon IDs on stat lines, capture all unlocked pets (including 000 count and Gem tier), and populate slot cards.

**Independent Test**: Copy a real Discord `owot` snippet containing `[1]`, `[2]`, `[3]` with weapon IDs on the following line; click "Đồng bộ Clipboard"; verify all 3 slot cards on the Team Manager tab are populated with matching pets and weapons.

- [x] T007 [US2] Implement multi-line regex parser in `InventoryService.TryParseTeamOutput` matching `\[(?<slot>[1-3])\]\s*(?:<[^>]+>\s*)?(?<pet>[a-zA-Z0-9_\-]+)\r?\n(?:Lvl\s+\d+|[^\r\n]*?)(?:(?<weaponId>[A-Z0-9]{6})\s+[\d.]+%)?` in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T008 [US2] Retain fallback single-line parser for `1. <:rarity:id> **name** weapon` in `InventoryService.TryParseTeamOutput` in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T009 [US2] Update `InventoryService.ParseTextAndSync` to parse all unlocked pets including 000 count and Gem tier, ignoring only `question`, and sort ComboBox items by `RarityRank` descending in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T010 [US2] Ensure `TeamManagerControl.cs` automatically populates the 3 slot cards with extracted animal names and weapon IDs when `ActiveTeamSynced` fires in `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: User Story 2 is complete. Realistic Discord team outputs and complete zoo catalogs are cleanly parsed.

---

## Phase 5: User Story 3 & 4 - Command Expansions & Smooth Vertical AutoScroll (Priority: P2)

**Goal**: Provide 6 Huntbot buttons, 7 Minigames buttons with 100-bet presets, and smooth vertical scrolling on the Quick Commands tab.

**Independent Test**: Open Quick Commands tab; scroll down vertically using mouse wheel; verify all 13 new buttons across Huntbot and Minigames groups are visible, operable, and start their respective cooldowns upon clicking.

- [x] T011 [US3] Add 6 Huntbot buttons (`owohb`, `owohb claim`, `owohb 1000`, `owohb upgrade eff 100`, `owohb upgrade dur 100`, `owohb upgrade gain 100`) to default configuration in `src/OwOStreamDeck/Services/ConfigService.cs`
- [x] T012 [US4] Add 7 Minigames buttons (`owomines 100`, `owohl 100`, `owosr 100`, `owocf 100`, `owos 100`, `owobj 100`, `owolottery 100` with 15s cooldown) to default configuration in `src/OwOStreamDeck/Services/ConfigService.cs`
- [x] T013 [US4] Configure `AutoScroll = true` and responsive vertical flow layout on `StreamDeckControl.cs` to enable smooth vertical scrolling through all command groups in `src/OwOStreamDeck/UI/StreamDeckControl.cs`

**Checkpoint**: User Stories 3 and 4 are complete. All 13 new commands are easily accessible via smooth scrolling.

---

## Phase 6: User Story 5 - Per-Slot Quick Removal & Smart Full Team Clear (Priority: P3)

**Goal**: Provide per-slot quick remove button `[X]` on each slot card, and configure "Gỡ Team cũ" to sequentially clear all active pets with 2.5s (2500ms) delay.

**Independent Test**: Place an animal in Slot 1. Click `✕` on Slot 1; verify `owo team remove <pet>` is sent and Slot 1 is cleared. Click "Gỡ Team cũ"; verify remaining team pets are removed with 2.5s pause.

- [x] T014 [US5] Add quick remove button `[X]` (`btnQuickRemove`, `✕`, `(288, 4)`) on each slot card in `TeamManagerControl.cs` to dispatch `owo team remove <pet>` and clear that slot in `ActiveTeam` in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [x] T015 [US5] Configure "Gỡ Team cũ" to read non-empty pets from `ActiveTeam` (falling back to current slot controls) and sequentially dispatch `owo team remove <pet>` with `Task.Delay(2500)` in `src/OwOStreamDeck/UI/TeamManagerControl.cs` and `src/OwOStreamDeck/Services/TeamService.cs`

**Checkpoint**: User Story 5 is complete. Individual pets or entire teams can be removed with safe Discord delays.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Build validation, release packaging, and end-to-end verification.

- [x] T016 Rebuild solution via `dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj --no-restore -p:NuGetAudit=false` and verify 0 errors, 0 warnings
- [x] T017 Publish Release build to `publish/OwOStreamDeck` and re-generate `publish/OwOStreamDeck.zip`
- [x] T018 Validate end-to-end workflows against test scenarios in `specs/005-actions-and-team-sync/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately.
- **Foundational (Phase 2)**: Depends on Phase 1 completion (T001-T002). Blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Phase 2. Delivers MVP (Instant Quick Actions without overlay).
- **User Story 2 (Phase 4)**: Depends on Phase 2. Delivers Realistic `owot` & Full Zoo sync.
- **User Stories 3 & 4 (Phase 5)**: Depend on Phase 2. Delivers Huntbot & Minigames groups with AutoScroll.
- **User Story 5 (Phase 6)**: Depends on US2 (`ActiveTeamConfig`). Delivers Per-slot remove & Team clear.
- **Polish (Phase 7)**: Depends on all user stories being complete.

---

## Implementation Strategy

### MVP First (User Story 1 Only)
1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational config updates
3. Complete Phase 3: Instant execution for Sell/Sac/Open actions (MVP)
4. Validate with Scenario 1 in `quickstart.md`

### Incremental Delivery
1. Foundation + US1 -> Instant farming actions (no modal interruption)
2. Add US2 -> Realistic multi-line `owot` Discord parsing (`[1]`, `[2]`, `[3]` with weapon IDs) & Full Zoo
3. Add US3 & US4 -> Huntbot + Minigames groups with smooth AutoScroll
4. Add US5 -> Slot quick remove `[X]` & 2.5s batch team clear
5. Phase 7 -> Final Release build & zip packaging
