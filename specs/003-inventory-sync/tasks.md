# Tasks: Smart Inventory Management, Production OwO Parser & Stable Dropdowns (003-inventory-sync)

**Input**: Design documents from `specs/003-inventory-sync/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`
**Tests**: Automated unit tests are omitted per user request; verification is performed against `quickstart.md`.
**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3, US4, US5, US6)
- Exact file paths included in all descriptions

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Extend data models and configure base pre-check commands.

- [x] T001 Extend `CommandItem` with `preCheckCommand` optional property in `src/OwOStreamDeck/Models/CommandItem.cs`
- [x] T002 Update `commands.json` default configuration adding `preCheckCommand` ("owozoo" for `sell_all`, `sacrifice_all`; "owoinv" for `open_lootbox`, `open_weapon_crate`) in `src/OwOStreamDeck/commands.json`
- [x] T003 [P] Update `InventoryModels.cs` defining `WeaponItem` with `Rarity`, `Quality`, `RarityRank`, `QualityValue`, and formatted `DisplayText` in `src/OwOStreamDeck/Models/InventoryModels.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core services and overlay UI components required by all user stories.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [x] T004 Implement `InventoryService.cs` core skeleton with `inventory.json` file I/O using `System.Text.Json` and thread-safe loading/saving in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T005 [P] Implement `SyncConfirmationOverlay.cs` UserControl with Discord Dark Mode layout (`#1E1F22`), 3 action buttons, and `TaskCompletionSource<SyncActionResult>` in `src/OwOStreamDeck/UI/SyncConfirmationOverlay.cs`
- [x] T006 Integrate `SyncConfirmationOverlay` into `MainForm` content area with `ShowSyncConfirmationAsync` helper in `src/OwOStreamDeck/MainForm.cs`

**Checkpoint**: Foundation ready - user story implementation can now begin.

---

## Phase 3: User Story 1 - Smart Pre-Action Check and Sync Confirmation Dialog (Priority: P1) 🎯 MVP

**Goal**: Automatically dispatch pre-check command to Discord, show non-blocking overlay dialog, and route user decision to update, skip, or cancel.

**Independent Test**: Click "Sell All" -> verify Discord receives `owozoo` first -> overlay appears with 3 buttons. Click "Hủy bỏ" -> cancels `owosell all`. Click "Bỏ qua & Thực hiện luôn" -> sends `owosell all`. Click "Đã Copy - Cập nhật & Thực hiện" -> parses clipboard and sends `owosell all`.

- [x] T007 [US1] Update `StreamDeckControl.cs` command click handler to detect `PreCheckCommand`, dispatch pre-check to Discord, display confirmation overlay, and route user action (`UpdateAndExecute`, `SkipAndExecute`, `Cancel`) in `src/OwOStreamDeck/UI/StreamDeckControl.cs`
- [x] T008 [US1] Ensure non-blocking dialog execution using `TaskCompletionSource` without freezing the WinForms message loop in `src/OwOStreamDeck/UI/SyncConfirmationOverlay.cs`

**Checkpoint**: At this point, User Story 1 (MVP) is fully functional and protects against accidental destructive actions.

---

## Phase 4: User Story 2 - Production-Accurate OwO Clipboard Parser & Multi-Page Upsert (Priority: P1)

**Goal**: Parse real-world OwO weapon output with named groups (`id`, `rarity`, `name`, `quality`), upsert weapons across multiple pages by ID in `inventory.json`, and expose manual sync and clear inventory actions.

**Independent Test**: Copy actual Discord weapon output (e.g. 15 items on page 1). Click "Đồng bộ thủ công từ Clipboard". Verify all weapons are parsed with ID, Rarity, Name, and Quality. Copy page 2 and sync again; verify page 2 weapons are added while page 1 weapons remain. Click "🗑️ Xóa Kho"; confirm; verify inventory is reset.

- [x] T009 [US2] Implement production-accurate Regex with named groups `(?<id>[A-Z0-9]+)\s+<:(?<rarity>[a-z]+):\d+>(?:<:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*\s+(?<quality>[\d.]+%)` skipping headers/filters in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T010 [US2] Implement multi-page upsert logic in `InventoryService.cs` keyed on `Id.ToUpperInvariant()` to preserve previously synced weapon pages in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T011 [US2] Implement `ClearInventory()` in `InventoryService.cs` resetting weapons/items and triggering change events in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T012 [US2] Add "📥 Đồng bộ thủ công từ Clipboard" and "🗑️ Xóa Kho" (with confirmation) buttons to `TeamManagerControl.cs` in `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: User Stories 1 AND 2 are both functional with production-accurate clipboard parsing and multi-page armory accumulation.

---

## Phase 5: User Story 3 - Stable ComboBox Interaction under `WS_EX_NOACTIVATE` via `WM_MOUSEACTIVATE` (Priority: P1)

**Goal**: Sửa triệt để lỗi ComboBox bị tự động rút lên khi bấm bằng cách chặn `WM_MOUSEACTIVATE (0x0021)` trong `WndProc`.

**Independent Test**: Open Team Manager tab. Click Slot 1 Weapon dropdown. Verify dropdown list opens stably, mouse hover/scroll operates smoothly without popup collapse, and text input works. Click any Stream Deck command button; verify focus is NOT stolen from Discord.

- [x] T013 [US3] Add P/Invoke `WindowFromPoint` and `GetClassName` imports in `DiscordService.cs` to identify window handles under mouse cursor in `src/OwOStreamDeck/Services/DiscordService.cs`
- [x] T014 [US3] Override `WndProc` in `MainForm.cs` to intercept `WM_MOUSEACTIVATE (0x0021)`, returning `MA_ACTIVATE (1)` for ComboBox/TextBox controls to prevent dropdown collapse and `MA_NOACTIVATE (3)` for command buttons in `src/OwOStreamDeck/MainForm.cs`

**Checkpoint**: ComboBox dropdowns now stay open stably with full keyboard/mouse interaction without breaking Discord focus protection.

---

## Phase 6: User Story 4 - Ranked & Formatted Weapon ComboBox Display with Precision Equip Dispatch (Priority: P2)

**Goal**: Display weapons formatted as `[MYTHIC] Culling Scythe (89.5%) - G7UM0G` sorted by rarity rank and quality descending, isolating the raw ID on team deployment.

**Independent Test**: Sync weapons of mixed rarities. Open Weapon dropdown; verify sorted order (`fabled` > `legendary` > `mythic` > `epic` > `rare` > `uncommon` > `common`). Select `[MYTHIC] Culling Scythe (89.5%) - G7UM0G` and deploy; verify Discord receives `owo equip G7UM0G <pet>`.

- [x] T015 [US4] Implement weapon sorting by `RarityRank` descending (`fabled` > `legendary` > `mythic` > `epic` > `rare` > `uncommon` > `common`) then `QualityValue` descending in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T016 [US4] Format ComboBox items as `[{RARITY_UPPER}] {Name} ({Quality}) - {Id}` and populate into Slot 1-3 ComboBoxes in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [x] T017 [US4] Update `TeamService.SanitizeWeaponId` to cleanly isolate the 6-character alphanumeric ID string for `owo equip <id> <animal>` dispatch in `src/OwOStreamDeck/Services/TeamService.cs`

**Checkpoint**: Weapon armory displays organized tier rankings and sends precision equip commands.

---

## Phase 7: User Story 5 - Automated Battle Count Tracking (Priority: P2)

**Goal**: Automatically increment `battle_count` in `inventory.json` for active team pets whenever "Battle" or "Combo Hunt+Battle" is clicked.

**Independent Test**: Assign `cow`, `wolf`, and `cat` in active team slots. Note `battle_count` in `inventory.json`. Click "Battle" (`owob`); verify `battle_count` increases by 1 for each pet. Click "Combo Hunt+Battle"; verify another increment of 1.

- [x] T018 [US5] Implement `IncrementBattleCount(IEnumerable<string> petNames)` in `InventoryService.cs` updating `battle_count` by 1 and auto-adding missing pets in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T019 [US5] Add `BattleExecuted` event in `StreamDeckControl.cs` and wire in `MainForm.cs` to increment battle counts for active team pets in `src/OwOStreamDeck/MainForm.cs`

**Checkpoint**: Pet battle experience tracking is now fully automated in the background.

---

## Phase 8: User Story 6 - Subtle Status Bar Hints on Read-Only Inspection Commands (Priority: P3)

**Goal**: Educate users with non-intrusive status bar hints when executing read-only commands.

**Independent Test**: Click `Zoo` (`owozoo`) or `Inventory` (`owoinv`) on Stream Deck. Verify command dispatches immediately and status bar displays: `🟢 Đã gửi [Lệnh]! 💡 Mẹo: Nhấn Ctrl+C kết quả trên Discord để đồng bộ kho.`

- [x] T020 [US6] Display `🟢 Đã gửi [Lệnh]! 💡 Mẹo: Nhấn Ctrl+C kết quả trên Discord để đồng bộ kho` on status bar for read-only inspection commands in `src/OwOStreamDeck/UI/StreamDeckControl.cs` and `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: All 6 user stories are complete and integrated.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Final build validation, asset copying, and end-to-end sanity verification.

- [x] T021 Build solution via `dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj` and verify all runtime JSON files exist in output directory
- [x] T022 Validate end-to-end workflows against test scenarios in `specs/003-inventory-sync/quickstart.md`

---

## Phase 10: UI Layout Polish, DropDownWidth Expansion & Scrap Data Elimination

**Purpose**: Fix dropdown text clipping, expand ComboBox dropdown width, fix label truncation, eliminate scrap data (#05 - 6, weapon names as pets), and use `owo team add <pet>` for battle team deployment.

- [x] T023 Update `TeamService.cs` deployment command to `owo team add <animal>` and `owo equip <weaponId> <animal>` in `src/OwOStreamDeck/Services/TeamService.cs`
- [x] T024 Fix ComboBox and Label dimensions (`lblPreset` 66px, `_cmbPresets` DropDownWidth 260px, `lblAnimal` 56px, `_cmbAnimal` DropDownWidth 220px, `lblWeapon` 50px, `_cmbWeapon` DropDownWidth 320px, `_btnDeployTeam` 320x38px) in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [x] T025 Implement dynamic `DropDownWidth` calculation with `TextRenderer.MeasureText` in `UpdateComboItems` in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [x] T026 Update `InventoryService.cs` with strict weapon regex `[A-Z0-9]{4,12}`, Unicode superscript parser, line separation, and `WeaponPetBlacklist` to completely eliminate scrap data in `src/OwOStreamDeck/Services/InventoryService.cs`
- [x] T027 Implement automatic data sanitization in `InventoryService.LoadInventory` and clean scrap data in `inventory.json` on disk
- [x] T028 Optimize deployment queue in `TeamService.BuildDeploymentQueue` using sequential `owo team add <animal>` and `owo equip <weaponId> <animal>` spaced by 2.5s (2500ms)
- [x] T029 Add "🗑️ Gỡ Team cũ" button in `TeamManagerControl.cs` sending sequential `owo team remove <animal>` with 2.5s delay to clear slots

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: Can start immediately.
- **Foundational (Phase 2)**: Depends on Phase 1 completion (T001-T003). Blocks all user stories.
- **User Story 1 (Phase 3)**: Depends on Phase 2. Delivers MVP (Pre-Action confirmation dialog).
- **User Story 2 (Phase 4)**: Depends on Phase 2. Implements production regex & multi-page upsert.
- **User Story 3 (Phase 5)**: Can proceed immediately after Phase 2 (`WndProc` drop-down fix).
- **User Story 4 (Phase 6)**: Depends on US2 (requires weapon attributes from parser).
- **User Story 5 (Phase 7)**: Depends on US2 (requires `InventoryService.IncrementBattleCount`).
- **User Story 6 (Phase 8)**: Depends on Phase 2.
- **Polish (Phase 9)**: Depends on all user stories being complete.

### Parallel Opportunities

- Within Phase 1: `T001` + `T002` and `T003` can run in parallel.
- Within Phase 2: `T005` (UI overlay) and `T004` (Service I/O) can run in parallel.
- User Story 3 (`WndProc` dropdown fix) can be implemented in parallel with User Story 2 (parser).

---

## Implementation Strategy

### MVP First (User Story 1 + US3 Dropdown Fix)
1. Complete Phase 1: Models & `commands.json`
2. Complete Phase 2: `InventoryService` skeleton & `SyncConfirmationOverlay`
3. Complete Phase 3: Pre-Action confirmation dialog (MVP)
4. Complete Phase 5: Sửa dứt điểm lỗi ComboBox bằng `WM_MOUSEACTIVATE`

### Incremental Delivery
1. Foundation + US1 + US3 -> Safe commands + fully stable dropdowns
2. Add US2 -> Production-accurate Regex parser & multi-page upsert
3. Add US4 -> Ranked weapon formatting (`[MYTHIC] ...`) & clean ID equip
4. Add US5 + US6 -> Battle count tracking & status hints
5. Run Phase 9 -> End-to-end validation with `quickstart.md`
