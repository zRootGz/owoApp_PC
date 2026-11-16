# Tasks: OwO Stream Deck

**Input**: Design documents from `specs/001-owo-stream-deck/` (`plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`).

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/`.

**Tests**: Unit tests are omitted in this initial phase per user request to prioritize immediate runnable application assembly and interactive desktop testing.

**Organization**: Tasks are grouped into setup, foundation, prioritized user stories (`[US1]` through `[US5]`), and final polish.

---

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., `[US1]`, `[US2]`, `[US3]`, `[US4]`, `[US5]`)
- Every task specifies exact file paths.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization, directory structure, configuration baseline, and theme definitions.

- [X] T001 Initialize C# 12 / .NET 8.0 Windows Forms project file with `<UseWindowsForms>true</UseWindowsForms>` in `src/OwOStreamDeck/OwOStreamDeck.csproj`
- [X] T002 [P] Create default commands configuration file with 15 commands and 3 groups in `src/OwOStreamDeck/commands.json`
- [X] T003 [P] Create Discord Dark Mode color tokens, fonts, and UI styling constants in `src/OwOStreamDeck/UI/DarkTheme.cs`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core data models, configuration loader, and Win32 P/Invoke Discord detection needed before UI and command dispatch.

**⚠️ CRITICAL**: Must complete before user story implementation.

- [X] T004 [P] Implement `CommandItem` and `SequenceStep` data models with validation rules in `src/OwOStreamDeck/Models/CommandItem.cs`
- [X] T005 [P] Implement `CommandGroup` and `CommandConfig` data models in `src/OwOStreamDeck/Models/CommandGroup.cs`
- [X] T006 Implement `ConfigService` in `src/OwOStreamDeck/Services/ConfigService.cs` to deserialize `commands.json` using `System.Text.Json` and auto-generate default configuration if missing
- [X] T007 Implement Win32 P/Invoke declarations (`user32.dll`) for window enumeration, Discord process matching, and `SetForegroundWindow` in `src/OwOStreamDeck/Services/DiscordService.cs`

**Checkpoint**: Foundation ready - data models, config loader, and Discord detection are operational.

---

## Phase 3: User Story 1 - One-Click Command Dispatch to Discord Without Losing Focus or IME Corruption (Priority: P1) 🎯 MVP

**Goal**: Deliver 100% reliable command dispatch into Discord's chat box using clipboard paste (`Ctrl+V`) and Enter with jitter delay (30ms - 80ms) without focus loss or Unikey/EVKey Telex/VNI corruption.

**Independent Test**: Focus the Discord chat input, click a command button; verify the exact command string arrives in Discord followed by Enter, without stealing focus or corrupting characters into Vietnamese accents.

- [X] T008 [US1] Implement `InputService` in `src/OwOStreamDeck/Services/InputService.cs` to execute clipboard text copying (`Clipboard.SetText`) followed by `SendKeys.SendWait("^v{ENTER}")` with randomized delay (30ms - 80ms)
- [X] T009 [US1] Implement Discord presence checking and status feedback in `src/OwOStreamDeck/Services/DiscordService.cs` to prevent key emissions and warn the user when Discord is closed or inactive

**Checkpoint**: At this point, command text can be dispatched cleanly into Discord with full Unikey immunity.

---

## Phase 4: User Story 2 - Independent Cooldown Timers and Global Reset (Priority: P1)

**Goal**: Provide independent per-button countdown timers that lock buttons, dim their colors, update remaining seconds (`Label (Xs)`), and support instantaneous unlocking via "Reset All Cooldowns".

**Independent Test**: Trigger a button; observe the button immediately disable, darken to `#1E1F22`, and count down to 0s before returning to normal. Trigger multiple buttons and click "Reset All Cooldowns" to verify immediate unlocking.

- [X] T010 [US2] Implement `CooldownManager` in `src/OwOStreamDeck/Services/CooldownManager.cs` using `CancellationTokenSource`, asynchronous 1-second interval countdown loops, and UI update callbacks
- [X] T011 [US2] Implement `ResetAll` method in `src/OwOStreamDeck/Services/CooldownManager.cs` to call `Cancel()` on all active cancellation tokens and restore all registered buttons to their ready state

**Checkpoint**: Buttons can run independent countdowns and be reset instantly via cancellation tokens.

---

## Phase 5: User Story 3 - Multi-Step Automated Sequence (Combo Hunt + Battle) (Priority: P2)

**Goal**: Provide a single "Combo Hunt+Battle" button that sends `owoh`, waits 1.2 seconds, sends `owob`, locks for 15 seconds, and ignores duplicate clicks during execution.

**Independent Test**: Click Combo Hunt+Battle; verify `owoh` is submitted, exactly ~1.2s delay elapses, `owob` is submitted, and the button enters 15s cooldown.

- [X] T012 [US3] Implement composite sequence execution supporting configurable `delay_after_ms` steps in `src/OwOStreamDeck/Services/InputService.cs`
- [X] T013 [US3] Integrate combo execution and lock guards into `CooldownManager` in `src/OwOStreamDeck/Services/CooldownManager.cs` to ensure non-reentrancy during sequence execution and safe cancellation upon reset

**Checkpoint**: Multi-step automated sequences execute reliably with precise inter-command pauses.

---

## Phase 6: User Story 4 - Compact, Always-On-Top Overlay Window (Priority: P2)

**Goal**: Create a compact (360x520px), frameless, Always-On-Top desktop window that never steals keyboard focus (`WS_EX_NOACTIVATE`) and can be dragged smoothly with mouse clicks.

**Independent Test**: Position the form over Discord; drag the header bar across monitors; click buttons while Discord chat is active and verify Discord's typing cursor is never displaced.

- [X] T014 [US4] Implement `MainForm` window properties with `TopMost = true`, `FormBorderStyle = FormBorderStyle.None`, 360x520px dimensions, and `WS_EX_NOACTIVATE = 0x08000000` override in `CreateParams` in `src/OwOStreamDeck/MainForm.cs`
- [X] T015 [US4] Implement custom header bar in `src/OwOStreamDeck/MainForm.cs` with title, window dragging via `ReleaseCapture` and `WM_NCLBUTTONDOWN`, minimize/close buttons, and a bottom status bar

**Checkpoint**: The overlay window stays permanently on top, drags smoothly, and never activates over Discord.

---

## Phase 7: User Story 5 - Categorized Visual Groups and Extensible Command Configuration (Priority: P3)

**Goal**: Dynamically render 3 visual groups (Farm chính, Quản lý & Kho đồ, Tiện ích nhanh) from `commands.json` with Discord Dark Mode styling and interactive state wiring.

**Independent Test**: Launch the app; verify 3 distinct sections with 15 styled buttons; edit `commands.json` and verify modified button labels or cooldowns update upon relaunch.

- [X] T016 [US5] Implement dynamic UI generator in `src/OwOStreamDeck/MainForm.cs` that builds group panels (`TableLayoutPanel`/`FlowLayoutPanel`) and styled buttons dynamically from `CommandConfig`
- [X] T017 [US5] Wire dynamic button click handlers to `InputService` and `CooldownManager` in `src/OwOStreamDeck/MainForm.cs` with live countdown text updates and visual state transitions
- [X] T018 [US5] Wire "Reset All Cooldowns" button (`#DA373C`) in the header bar to trigger `CooldownManager.ResetAll()` and update the status bar in `src/OwOStreamDeck/MainForm.cs`

**Checkpoint**: The complete user interface is populated dynamically from configuration and fully interactive.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Application entry point, crash handling, build verification, and end-to-end quickstart validation.

- [X] T019 Implement application entry point (`STAThread`), DPI awareness, and unhandled exception safety in `src/OwOStreamDeck/Program.cs`
- [X] T020 Compile and build solution via `dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj`
- [X] T021 Execute end-to-end quickstart validation scenarios from `specs/001-owo-stream-deck/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

```text
Phase 1: Setup
    ↓
Phase 2: Foundational (BLOCKS all user stories)
    ↓
┌───────────────────┬───────────────────┐
│ Phase 3: [US1]    │ Phase 4: [US2]    │
│ Input Dispatch    │ Cooldown Manager  │
└─────────┬─────────┴─────────┬─────────┘
          │                   │
          ▼                   ▼
     Phase 5: [US3] Combo Sequence
          ↓
     Phase 6: [US4] Form & Drag (Always-on-Top)
          ↓
     Phase 7: [US5] Dynamic UI & Event Wiring
          ↓
     Phase 8: Polish & Build Verification
```

### User Story Dependencies

- **US1 (Dispatch)**: Depends on Phase 2 (Data models & Discord detection).
- **US2 (Cooldowns)**: Depends on Phase 2 (Data models).
- **US3 (Combo)**: Depends on US1 (Dispatch) and US2 (Cooldown cancellation).
- **US4 (Window & Overlay)**: Depends on Phase 2.
- **US5 (Dynamic UI Wiring)**: Depends on US1, US2, US3, US4, and `ConfigService`.

---

## Parallel Execution Opportunities

- **Phase 1**: `T002` (`commands.json`) and `T003` (`DarkTheme.cs`) can run in parallel.
- **Phase 2**: `T004` (`CommandItem.cs`) and `T005` (`CommandGroup.cs`) can run in parallel.
- **Phase 3 & Phase 4**: `T008` (`InputService`) and `T010` (`CooldownManager`) operate on independent service files and can be written in parallel.

---

## Implementation Strategy

### MVP First (Phases 1-3)
1. Complete Setup (`T001`-`T003`) and Foundation (`T004`-`T007`).
2. Implement Input Dispatch (`T008`-`T009`).
3. Verify that typing and clipboard dispatch into Discord work without Unikey corruption.

### Incremental Delivery (Phases 4-7)
1. Add Cooldown management and Reset All (`T010`-`T011`).
2. Add Combo Hunt+Battle sequence logic (`T012`-`T013`).
3. Assemble the frameless `WS_EX_NOACTIVATE` window (`T014`-`T015`).
4. Dynamically generate the 3 groups and 15 buttons from `commands.json` (`T016`-`T018`).
5. Compile and validate end-to-end (`T019`-`T021`).
