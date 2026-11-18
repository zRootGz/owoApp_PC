# Tasks: Full Zoo Recognition & Active Battle Team Sync

**Input**: Design documents from `specs/004-active-team-sync/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`
**Tests**: Automated unit tests are omitted per user request; verification is performed against `quickstart.md`.
**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3, US4)
- Exact file paths included in all descriptions

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Extend data models to support pet rarity ranking and active battle team representation.

- [x] T001 Extend `PetItem` with `string? Rarity` and `int RarityRank` calculation (`gem` = 8, `fabled` = 7, `legendary` = 6, `mythic` = 5, `epic` = 4, `rare` = 3, `uncommon` = 2, `common` = 1, other = 0) in `src/OwOStreamDeck/Models/InventoryModels.cs`
- [x] T002 [P] Create `ActiveTeamConfig` and `TeamSlotInfo` models and add `public ActiveTeamConfig? ActiveTeam` property to `InventoryData` in `src/OwOStreamDeck/Models/InventoryModels.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core services and data management methods required by all user stories.

**⚠️ CRITICAL**: Must complete before user story implementation.

- [x] T003 Update `InventoryService.cs` to load, serialize, and persist `ActiveTeam` in `inventory.json`, and declare `event Action<ActiveTeamConfig>? ActiveTeamSynced` in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T004 Update `InventoryService.GetPets()` to sort animals by `RarityRank` descending, then `Name` ascending in `src/OwOStreamDeck/Services/InventoryService.cs`

**Checkpoint**: Foundation ready - models and service layer prepared for user stories.

---

## Phase 3: User Story 1 - Full Zoo Synchronization with Zero-Count & Gem-Tier Animals (Priority: P1) 🎯 MVP

**Goal**: Parse and retain all unlocked pets from `owozoo`, including zero-count pets (`000` / `0`) and Gem-tier animated emotes (`<a:gem:...>`, `<a:gcamel:...>`), while discarding locked slot placeholders (`question`).

**Independent Test**: Copy sample `owozoo` containing zero-count pets and Gem-tier emotes into clipboard; click "Đồng bộ Clipboard"; verify all unlocked pets appear in `inventory.json` and animal dropdowns, while `question` is ignored.

- [x] T005 [US1] Implement line-level rarity header detection matching `^<a?:(?<rarity>[a-z]+):\d+>` in `InventoryService.ParseTextAndSync` in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T006 [US1] Update per-pet regex in `InventoryService.ParseTextAndSync` to match `(?::(?<name>[a-zA-Z0-9_\-]+):|<a?:(?<name>[a-zA-Z0-9_\-]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)`, converting superscript `⁰⁰⁰` and standard digits to integers in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T007 [US1] Update `IsValidPetOrItemName` and `UpsertPetOrItem` to allow `count >= 0`, assign line `Rarity`, and explicitly reject placeholder names (`question`, `?`) in `src/OwOStreamDeck/Services/InventoryService.cs`

**Checkpoint**: User Story 1 (MVP) is fully functional. All unlocked pets including count 0 and Gem tier are saved and prioritized in dropdowns.

---

## Phase 4: User Story 2 - Synchronize & Populate Current Battle Team from Discord (`owot`) (Priority: P1)

**Goal**: Parse `owot` / `owo team` Discord messages, extract the 3 active pets and equipped weapons, save to `ActiveTeam` in `inventory.json`, and automatically populate them into the 3 slot cards on `TeamManagerControl`.

**Independent Test**: Copy a Discord `owot` output; click "Đồng bộ Clipboard"; verify Slot 1, 2, and 3 are automatically filled with the extracted pets and weapons.

- [x] T008 [US2] Implement team parsing logic in `InventoryService.ParseTextAndSync` detecting `'s team` / `'s Team` and matching slot lines with `(?<slot>[1-3])\.\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*\*\*(?<name>[^*]+)\*\*(?:\s+.*?(?:`(?<weapon>[A-Z0-9]{4,12})`|\[(?<weapon>[A-Z0-9]{4,12})\]))?` in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T009 [US2] Update `_cachedData.ActiveTeam` with the 3 extracted slot animals/weapons, fire `ActiveTeamSynced?.Invoke(_cachedData.ActiveTeam)`, and save to `inventory.json` in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T010 [US2] Subscribe to `ActiveTeamSynced` in `TeamManagerControl.cs` and automatically populate `_cmbAnimal1..3` and `_cmbWeapon1..3` on the UI thread in `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: User Story 2 is complete. Copying `owot` instantly imports the battle team into desktop slot cards.

---

## Phase 5: User Story 3 - Per-Slot Quick Remove Button ("Gỡ" / `✕`) (Priority: P2)

**Goal**: Provide a quick remove button `✕` on each slot card that immediately dispatches `owo team remove <animal>` for that specific slot and clears its UI fields.

**Independent Test**: Place an animal in Slot 1. Click `✕` on Slot 1 card; verify `owo team remove <pet>` is sent to Discord and Slot 1 inputs are cleared.

- [x] T011 [US3] Add a quick remove button (`btnQuickRemove`, text `"✕"`, size `22x20`, top-right `(292, 4)`) to `CreateSlotCard` in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [x] T012 [US3] Implement per-slot remove click handler dispatching `owo team remove <animal>` to Discord via `InputService.SendCommandToDiscord`, resetting the slot ComboBoxes, and clearing that slot in `ActiveTeam` in `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: User Story 3 is complete. Individual pets can be cleared with a single click.

---

## Phase 6: User Story 4 - Smart Full Team Clear ("Gỡ Team cũ") from Active Team (Priority: P2)

**Goal**: Update "🗑️ Gỡ Team cũ" to read the 3 pets from `ActiveTeam` (falling back to current slot controls) and sequentially dispatch `owo team remove <animal>` with safe delays.

**Independent Test**: Sync an active team; click "🗑️ Gỡ Team cũ"; verify each pet is removed sequentially with safe delay.

- [x] T013 [US4] Update `TeamService.BuildClearTeamQueue` in `src/OwOStreamDeck/Services/TeamService.cs` to prioritize non-empty animals from `ActiveTeamConfig` when available
- [x] T014 [US4] Update `OnClearTeamClick` in `src/OwOStreamDeck/UI/TeamManagerControl.cs` to clear `ActiveTeam` in `InventoryService` upon successful full team removal and reset all slot inputs

**Checkpoint**: All user stories are complete and integrated.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Build validation, release packaging, and end-to-end verification.

- [x] T015 Rebuild solution via `dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj -p:NuGetAudit=false` and verify 0 errors, 0 warnings
- [x] T016 Publish Release build to `publish/OwOStreamDeck` and re-generate `publish/OwOStreamDeck.zip`
- [x] T017 Validate end-to-end workflows against test scenarios in `specs/004-active-team-sync/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: Can start immediately.
- **Foundational (Phase 2)**: Depends on Phase 1 completion (T001-T002). Blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Phase 2. Delivers MVP (Full Zoo & Gem-tier parser).
- **User Story 2 (Phase 4)**: Depends on Phase 2. Delivers Live Team sync from `owot`.
- **User Story 3 (Phase 5)**: Can proceed after Phase 2 (Per-slot quick remove UI).
- **User Story 4 (Phase 6)**: Depends on US2 (`ActiveTeamConfig`) & US3.
- **Polish (Phase 7)**: Depends on all user stories being complete.

---

## Implementation Strategy

### MVP First (User Story 1 Only)
1. Complete Phase 1: Models & `RarityRank`
2. Complete Phase 2: Foundational service methods
3. Complete Phase 3: Zoo parser supporting 000 count & Gem tier (MVP)
4. Validate with Scenario 1 in `quickstart.md`

### Incremental Delivery
1. Foundation + US1 -> Complete collection catalog with Gem priority
2. Add US2 -> Live battle team sync from Discord `owot`
3. Add US3 -> Per-slot quick remove buttons (`✕`)
4. Add US4 -> Full team clear from active team
5. Run Phase 7 -> Final build and packaging
