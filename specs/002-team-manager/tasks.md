# Tasks: Team Manager (002-team-manager)

**Input**: Design documents from `specs/002-team-manager/` (`plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`).

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`.

**Tests**: Unit tests are omitted in this initial phase per user request to prioritize immediate runnable application assembly and interactive desktop testing.

**Organization**: Tasks are grouped into setup, foundation, prioritized user stories (`[US1]` through `[US4]`), and final polish.

---

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., `[US1]`, `[US2]`, `[US3]`, `[US4]`)
- Every task specifies exact file paths.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project configuration updates, default preset file, and theme tokens for tabs and inputs.

- [X] T001 [P] Update project configuration to include `teams.json` in output directory in `src/OwOStreamDeck/OwOStreamDeck.csproj`
- [X] T002 [P] Create default team preset configuration file with initial starter team in `src/OwOStreamDeck/teams.json`
- [X] T003 [P] Add tab navigation colors and input textbox style tokens to `src/OwOStreamDeck/UI/DarkTheme.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core team models, preset serialization, and input sanitization services.

**⚠️ CRITICAL**: Must complete before user story implementation.

- [X] T004 [P] Implement `TeamSlot` and `TeamPreset` data models with role attributes in `src/OwOStreamDeck/Models/TeamPreset.cs`
- [X] T005 [P] Implement `TeamConfig` root configuration model in `src/OwOStreamDeck/Models/TeamConfig.cs`
- [X] T006 Implement `TeamService` in `src/OwOStreamDeck/Services/TeamService.cs` to deserialize/serialize `teams.json` and sanitize animal names and weapon IDs

**Checkpoint**: Foundation ready - team data structures and persistence service are operational.

---

## Phase 3: User Story 1 - 3-Slot Team Configuration and Automated Deployment (Priority: P1) 🎯 MVP

**Goal**: Deliver a 3-slot builder (Tanker, Damage, Support) and an automated deployment engine sequentially dispatching `owot add` and `owo equip` commands with 1.5s safe delays into Discord.

**Independent Test**: Fill Slot 1 (`cow`, weapon `104`) and Slot 2 (`wolf`), leave Slot 3 empty; click "Trang bị toàn bộ Team"; verify `owot add cow`, 1.5s delay, `owo equip 104 cow`, 1.5s delay, `owot add wolf` are sent to Discord without IME corruption.

- [X] T007 [US1] Implement deployment queue builder and 1.5-second sequential command dispatcher with cancellation support in `src/OwOStreamDeck/Services/TeamService.cs`
- [X] T008 [US1] Implement 3-slot UI cards (Tanker, Damage, Support) and "Trang bị toàn bộ Team" action button with live progress reporting in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [X] T009 [US1] Implement selective window activation on `MouseDown` and `GotFocus` for all slot textboxes to allow typing under `WS_EX_NOACTIVATE` in `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: At this point, users can configure slots and automatically deploy full teams with 1.5s pauses without losing Discord focus.

---

## Phase 4: User Story 2 - Team Presets Persistence and Quick Switching (Priority: P1)

**Goal**: Allow saving current slot configurations under custom preset names in `teams.json` and quick-switching via a ComboBox to auto-fill the 3 slots in < 50ms.

**Independent Test**: Configure slots, save as "Team Boss", switch dropdown to "Team Mặc Định", then re-select "Team Boss"; verify all fields immediately restore saved pet names and weapon IDs.

- [X] T010 [US2] Implement preset ComboBox binding, selection change handling, and automatic slot field populating in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [X] T011 [US2] Implement "Lưu Đội hình" action to persist new or modified presets into `teams.json` and refresh the dropdown list in `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: Presets can be saved, updated, and recalled instantly through the dropdown.

---

## Phase 5: User Story 3 - Quick Team & Inventory Inspection Shortcuts (Priority: P2)

**Goal**: Provide 3 quick inspection buttons (`Xem Team` - `owot`, `Kho Vũ Khí` - `owow`, `Kho Thú` - `owozoo`) at the top of the Team Manager tab with independent 5-second cooldowns.

**Independent Test**: Click "Xem Team"; verify `owot` + Enter arrives in Discord and the button enters a 5-second cooldown. Repeat for "Kho Vũ Khí" (`owow`) and "Kho Thú" (`owozoo`).

- [X] T012 [US3] Implement top inspection bar with buttons for `Xem Team`, `Kho Vũ Khí`, and `Kho Thú` in `src/OwOStreamDeck/UI/TeamManagerControl.cs`
- [X] T013 [US3] Wire inspection buttons to `InputService` and `CooldownManager` with 5-second countdown timers in `src/OwOStreamDeck/UI/TeamManagerControl.cs`

**Checkpoint**: Quick inspection shortcuts are functional with cooldown protection.

---

## Phase 6: User Story 4 - Seamless Tabbed Overlay Navigation in Discord Dark Mode (Priority: P2)

**Goal**: Implement a custom Tab Bar (`🎮 Lệnh Nhanh` and `👥 Quản lý Team`) below the header, toggling between `StreamDeckControl` and `TeamManagerControl` while preserving running cooldowns and typed data.

**Independent Test**: Start a 15s cooldown on the main board; switch to Team Manager tab and type text; switch back to main board; verify cooldown is still ticking and switching is instant without flickering.

- [X] T014 [US4] Implement custom Tab Navigation Bar with Discord Dark Mode styling in `src/OwOStreamDeck/MainForm.cs`
- [X] T015 [US4] Refactor main command board into `StreamDeckControl` and integrate both panels into `MainForm.cs` with visibility toggling
- [X] T016 [US4] Wire the header "Reset All" button to abort running team deployments in addition to resetting button cooldowns in `src/OwOStreamDeck/MainForm.cs`

**Checkpoint**: Tab navigation is complete, preserving state and cooldowns across tab switches.

---

## Phase 7: Polish & Verification

**Purpose**: Build compilation, styling adjustments, and end-to-end scenario validation.

- [X] T017 Compile and verify solution via `dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj`
- [X] T018 Execute end-to-end quickstart validation scenarios from `specs/002-team-manager/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

```text
Phase 1: Setup (teams.json, DarkTheme)
    ↓
Phase 2: Foundational (Models, TeamService)
    ↓
┌───────────────────────────────────────┐
│ Phase 3: [US1] 3-Slot Builder & Deploy│
└───────────────────┬───────────────────┘
                    │
                    ▼
┌───────────────────┴───────────────────┐
│ Phase 4: [US2] Preset Persistence     │
└───────────────────┬───────────────────┘
                    │
                    ▼
┌───────────────────┴───────────────────┐
│ Phase 5: [US3] Quick Inspection       │
└───────────────────┬───────────────────┘
                    │
                    ▼
┌───────────────────┴───────────────────┐
│ Phase 6: [US4] Tab Navigation in Form │
└───────────────────┬───────────────────┘
                    │
                    ▼
Phase 7: Polish & Verification
```

### User Story Dependencies

- **US1 (3-Slot Builder & Deploy)**: Depends on Phase 2 (`TeamService`, Models, `InputService`).
- **US2 (Presets Persistence)**: Depends on US1 (reads/writes slot inputs from `TeamManagerControl`).
- **US3 (Quick Inspection)**: Depends on Phase 2 and `CooldownManager`.
- **US4 (Tab Navigation)**: Integrates `TeamManagerControl` into `MainForm`.

---

## Parallel Execution Opportunities

- **Phase 1**: `T001` (`OwOStreamDeck.csproj`), `T002` (`teams.json`), and `T003` (`DarkTheme.cs`) can run in parallel.
- **Phase 2**: `T004` (`TeamPreset.cs`) and `T005` (`TeamConfig.cs`) can run in parallel.
- **Phase 5**: Quick inspection buttons (`T012`, `T013`) can be built in parallel with preset wiring.

---

## Implementation Strategy

### MVP First (Phases 1-3)
1. Set up `teams.json` and models (`T001`-`T006`).
2. Build 3-slot inputs and sequential 1.5s deployment with focus activation (`T007`-`T009`).
3. Verify that team deployment commands dispatch cleanly to Discord.

### Incremental Delivery (Phases 4-6)
1. Add preset saving and ComboBox auto-fill (`T010`-`T011`).
2. Add quick inspection buttons (`T012`-`T013`).
3. Embed Tab Bar into `MainForm` and wire panel toggling (`T014`-`T016`).
4. Build and run end-to-end validation (`T017`-`T018`).
