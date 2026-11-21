# Tasks: Hands-Free Quality of Life (v1.2.0)

**Input**: Design documents from `/specs/006-hands-free-qol/` (`spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`)  
**Prerequisites**: plan.md, spec.md, data-model.md, contracts/  
**Tests**: Unit tests are omitted per user specification; verification is performed via CLI smoke test (`--test`) and end-to-end user scenarios.  
**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

---

## Phase 1: Setup (Configuration & Display Hints)

**Purpose**: Update command labels to provide visual hotkey hints to the user.

- [X] T001 [P] Update command labels in `src/OwOStreamDeck/commands.json` to display visual hints: `"⚡ Combo Hunt+Battle [F1]"` for `combo_hb` and `"Pray [F2]"` for `pray`.
- [X] T002 [P] Verify default configuration initialization in `src/OwOStreamDeck/Services/ConfigService.cs` ensures existing installations safely receive the updated hotkey labels.

---

## Phase 2: Foundational (Cooldown Notification Infrastructure)

**Purpose**: Core event-driven foundation in `CooldownManager` required for hotkey state checks and audio triggers.

- [X] T003 Add `public event Action<string>? CooldownCompleted;` to `src/OwOStreamDeck/Services/CooldownManager.cs` and fire it in `TriggerCommandAsync` upon successful countdown completion (`RemainingSeconds == 0` when `!cts.IsCancellationRequested`).
- [X] T004 Expose helper method `public bool IsInCooldown(string buttonId)` and verify state checks in `src/OwOStreamDeck/Services/CooldownManager.cs` to prevent race conditions during hotkey and button dispatches.

**Checkpoint**: Foundation ready - User Story implementation can begin.

---

## Phase 3: User Story 1 - Global Hotkeys (Priority: P1) 🎯 MVP

**Goal**: Allow players to press F1 anywhere on Windows to trigger Combo Hunt+Battle and F2 for Pray, ignoring keypresses while on cooldown and unregistering cleanly on exit.

**Independent Test**: Minimize the app, press F1 in another window, verify Combo Hunt+Battle is dispatched to Discord, press F1 again during countdown and verify no duplicate commands are sent, and close app to ensure clean deregistration.

### Implementation for User Story 1

- [X] T005 [US1] Add `TriggerCommandById(string commandId)` to `src/OwOStreamDeck/UI/StreamDeckControl.cs` to find the target `CommandItem`, check `!_cooldownManager.IsInCooldown(commandId)`, and invoke the button click action asynchronously.
- [X] T006 [US1] Add P/Invoke declarations for `RegisterHotKey`, `UnregisterHotKey`, and constants `WM_HOTKEY (0x0312)`, `VK_F1 (0x70)`, `VK_F2 (0x71)`, `HOTKEY_ID_F1 (1)`, `HOTKEY_ID_F2 (2)` to `src/OwOStreamDeck/MainForm.cs`.
- [X] T007 [US1] Register `F1` and `F2` in `OnHandleCreated` and unregister both hotkeys in `OnFormClosed` in `src/OwOStreamDeck/MainForm.cs`.
- [X] T008 [US1] Override `WndProc(ref Message m)` in `src/OwOStreamDeck/MainForm.cs` to catch `WM_HOTKEY` and route `HOTKEY_ID_F1` to `_streamDeckControl.TriggerCommandById("combo_hb")` and `HOTKEY_ID_F2` to `_streamDeckControl.TriggerCommandById("pray")`.

**Checkpoint**: At this point, User Story 1 is fully functional and delivers the core Hands-Free MVP experience.

---

## Phase 4: User Story 2 - Cooldown Audio Cue (Priority: P2)

**Goal**: Play a gentle system audio chime (`SystemSounds.Asterisk`) when Combo Hunt+Battle or Pray reaches 0s, with a title bar speaker toggle (🔊/🔇) to enable or mute sound.

**Independent Test**: Enable audio toggle, trigger Combo Hunt+Battle, verify chime plays at 0s, mute audio toggle, trigger again, verify silence at 0s.

### Implementation for User Story 2

- [X] T009 [US2] Add speaker toggle button `_btnAudioToggle` (`🔊` / `🔇`) and state field `bool _isSoundEnabled = true` to the header of `src/OwOStreamDeck/MainForm.cs`.
- [X] T010 [US2] Subscribe to `_cooldownManager.CooldownCompleted` in `src/OwOStreamDeck/MainForm.cs` to invoke `System.Media.SystemSounds.Asterisk.Play()` when `_isSoundEnabled` is true and command ID is `"combo_hb"` or `"pray"`.
- [X] T011 [US2] Style `_btnAudioToggle` in `src/OwOStreamDeck/MainForm.cs` with Discord Dark Theme hover effects and dynamic tooltip ("Âm thanh thông báo: Bật" / "Âm thanh thông báo: Tắt").

**Checkpoint**: User Stories 1 and 2 both work seamlessly together for eyes-free background gameplay.

---

## Phase 5: User Story 3 - Mini / Compact Mode (Priority: P3)

**Goal**: Shrink the application into an ultra-compact horizontal bar (360x105px) displaying only the 2 primary action buttons side-by-side, with full countdown mirroring and restore capability.

**Independent Test**: Click mini toggle `🗕`, verify window resizes to 105px height, tabs and status bar hide, dual buttons display countdown accurately, and clicking `🗖` restores the complete normal layout.

### Implementation for User Story 3

- [X] T012 [US3] Create `_miniContainer` panel (Height = 52px) in `src/OwOStreamDeck/UI/StreamDeckControl.cs` containing two `CommandButton`s (`_btnMiniCombo` and `_btnMiniPray`) with Discord Dark Theme styling and cooldown synchronization.
- [X] T013 [US3] Implement `SetMiniMode(bool isMini)` in `src/OwOStreamDeck/UI/StreamDeckControl.cs` to toggle visibility between the full `_scrollPanel` and the compact `_miniContainer`.
- [X] T014 [US3] Add Mini Mode toggle button `_btnMiniMode` (`🗕` / `🗖`) to the header in `src/OwOStreamDeck/MainForm.cs`.
- [X] T015 [US3] Implement window resize and layout toggle in `src/OwOStreamDeck/MainForm.cs`: save `_normalSize`, toggle `_tabBarPanel.Visible`, `_statusPanel.Visible`, adjust `this.MinimumSize` and `this.Size` to `(360, 105)`, and delegate view mode to `_streamDeckControl.SetMiniMode(isMini)`.

**Checkpoint**: All three user stories are complete and independently functional.

---

## Phase 6: Polish & Verification

**Purpose**: System integration verification, smoke test updates, and release packaging.

- [X] T016 Update smoke test routine in `src/OwOStreamDeck/Program.cs` to validate hotkey commands (`combo_hb`, `pray`), audio cue triggers, and `CooldownCompleted` event dispatching.
- [X] T017 Build and run smoke test with `dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj --no-restore -p:NuGetAudit=false` and `dotnet run --project src/OwOStreamDeck/OwOStreamDeck.csproj --no-build -- --test`.
- [X] T018 Publish Release package to `publish/OwOStreamDeck` and generate updated `publish/OwOStreamDeck.zip`.

---

## Dependencies & Execution Order

### Phase Dependencies
- **Phase 1 (Setup)**: No dependencies - can start immediately.
- **Phase 2 (Foundational)**: Depends on Phase 1 - BLOCKS all User Stories.
- **Phase 3 (User Story 1 - P1)**: Depends on Phase 2 - MVP increment.
- **Phase 4 (User Story 2 - P2)**: Depends on Phase 2 - Can run in parallel with US1 or after US1.
- **Phase 5 (User Story 3 - P3)**: Depends on Phase 2 and Phase 3 (needs `TriggerCommandById` and `StreamDeckControl`).
- **Phase 6 (Polish & Verification)**: Depends on all User Stories being complete.

---

## Implementation Strategy

### MVP First (User Story 1)
1. Complete T001–T002 (Setup).
2. Complete T003–T004 (Foundational CooldownManager).
3. Complete T005–T008 (Global Hotkeys).
4. **VALIDATE MVP**: Test F1/F2 background dispatching.

### Incremental Delivery
1. Add Phase 4 (T009–T011): Cooldown Audio Cue + Title bar toggle.
2. Add Phase 5 (T012–T015): Mini / Compact View.
3. Complete Phase 6 (T016–T018): Smoke tests, Release build, and Zip packaging.
