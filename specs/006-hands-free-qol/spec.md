# Feature Specification: Hands-Free Quality of Life (v1.2.0)

**Feature Branch**: `[006-hands-free-qol]`

**Created**: 2026-11-22

**Status**: Draft

**Input**: User description: "Nâng cấp ứng dụng OwO Stream Deck lên phiên bản v1.2.0 với bộ 3 tính năng tiện ích rảnh tay an toàn (Hands-Free Quality of Life) đồng bộ giao diện Discord Dark Mode: 1. Phím tắt toàn cục (Global Hotkeys): F1 cho Combo Hunt+Battle, F2 cho Pray. 2. Âm thanh báo hồi chiêu (Cooldown Audio Cue): toggle loa trên title bar, phát chuông khi Combo hoặc Pray hồi xong. 3. Chế độ Thu gọn (Mini / Compact Mode): thu nhỏ thành thanh điều khiển siêu gọn 95px-110px với 2 nút chính."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Global Hotkeys for Background Gameplay (Priority: P1)

As a Discord OwO player who multitasks (browsing the web, coding, watching videos, or playing games in another window),
I want to trigger essential repetitive actions via global keyboard hotkeys (F1 for Combo Hunt+Battle, F2 for Pray) without having to click or switch focus back to the OwO Stream Deck application,
So that I can farm and pray effortlessly in the background while avoiding double-triggering during cooldowns.

**Why this priority**:
This is the core Hands-Free interaction. Eliminating window switching drastically improves user efficiency and makes background farming seamless.

**Independent Test**:
Can be fully tested by minimizing or unfocusing the application, pressing F1 or F2 in another active program (e.g. web browser or Discord), verifying that the action is sent to Discord when ready, and verifying that subsequent presses during the cooldown period are safely ignored.

**Acceptance Scenarios**:
1. **Given** the application is running in the background and "Combo Hunt+Battle" is ready (cooldown = 0), **When** the user presses `F1` anywhere on Windows, **Then** the Combo Hunt+Battle sequence is sent to Discord and the 15-second cooldown is initiated.
2. **Given** "Combo Hunt+Battle" is currently cooling down (timer > 0), **When** the user presses `F1`, **Then** the request is safely discarded without sending any duplicate commands to Discord and without interrupting the active countdown.
3. **Given** the application is in the background and "Pray" is ready, **When** the user presses `F2`, **Then** the Pray command is sent to Discord and the 300-second cooldown is initiated.
4. **Given** "Pray" is on cooldown, **When** the user presses `F2`, **Then** the keypress is safely ignored.
5. **Given** the user views the main interface, **Then** the buttons visually indicate their assigned global hotkeys (e.g. `⚡ Combo Hunt+Battle [F1]` and `Pray [F2]`).
6. **Given** the user exits or closes the application, **Then** all registered global hotkeys are released cleanly so they return to normal system behavior.

---

### User Story 2 - Audio Cue on Primary Cooldown Readiness (Priority: P2)

As an active player focusing on other tasks,
I want to hear a gentle sound notification the exact moment my primary farming action (Combo Hunt+Battle or Pray) completes its cooldown,
So that I know when to press the hotkey without constantly watching the on-screen countdown timer.

**Why this priority**:
Complements Global Hotkeys to enable true "eyes-free" gameplay. The user hears the cue and immediately presses F1 or F2.

**Independent Test**:
Can be fully tested by triggering Combo Hunt+Battle (15s cooldown) with audio enabled, waiting for the countdown to hit 0, and confirming a gentle audio chime plays. Can also be tested by toggling the audio mute button on the title bar and verifying silence when disabled.

**Acceptance Scenarios**:
1. **Given** the audio toggle is enabled (default state with speaker icon `🔊`), **When** the 15-second cooldown for "Combo Hunt+Battle" reaches 0, **Then** the application plays a distinct, pleasant, non-intrusive chime.
2. **Given** the audio toggle is enabled, **When** the 300-second cooldown for "Pray" reaches 0, **Then** the application plays the completion audio cue.
3. **Given** any secondary button (e.g. Sell All, Sacrifice All, Minigames, Check Huntbot) completes its cooldown, **Then** NO audio cue is played, preventing sound fatigue and notification spam.
4. **Given** the user clicks the audio toggle button on the title bar, **Then** the state switches to muted (displaying `🔇`), and no audio cues are played upon cooldown completion until toggled back on.
5. **Given** the application restarts, **Then** the audio toggle setting retains the user's last preferred state (or defaults to enabled if unconfigured).

---

### User Story 3 - Mini / Compact Mode for Minimal Desktop Footprint (Priority: P3)

As a user with limited screen space or who wants to keep the utility visible at a corner of the screen,
I want to switch into a Mini Mode that shrinks the window into an ultra-compact bar showing only the 2 primary actions,
So that the tool occupies minimal desktop space and stays out of the way of my main work.

**Why this priority**:
High quality-of-life visual enhancement. Offers a streamlined floating widget experience for users who only need the two primary actions during continuous sessions.

**Independent Test**:
Can be tested by clicking the Mini Mode toggle button on the title bar, verifying the window transitions to a compact horizontal bar (~95px-110px height) hiding tabs and secondary buttons while keeping the 2 primary buttons accessible, and clicking the expand button to restore the full UI.

**Acceptance Scenarios**:
1. **Given** the application is in standard mode (360x540px), **When** the user clicks the Mini Mode toggle button on the title bar, **Then** the interface transitions into Mini Mode:
   - Window height reduces to compact dimensions (between 95px and 110px).
   - The Tab selection bar, status bar, and secondary button groups are hidden.
   - The header remains visible with essential window controls (title, Mini Mode restore toggle, Audio toggle, Reset All, Minimize, Close).
   - Exactly the 2 primary action buttons ("⚡ Combo Hunt+Battle [F1]" and "Pray [F2]") are displayed side-by-side with full countdown timers and cooldown visual states.
2. **Given** the application is in Mini Mode, **When** the user clicks the restore/expand toggle button on the title bar, **Then** the window smoothly restores its full size, unhiding the Tab bar, active content tab, and status bar.
3. **Given** the window is in Mini Mode, **When** the user clicks anywhere on the compact header, **Then** window dragging remains fully functional to reposition the mini bar anywhere on screen.

---

### Edge Cases

- **Hotkey collision with another running application**: If the system cannot register F1 or F2 because another application has already registered them exclusively, the application MUST log a warning and continue normal operation without crashing.
- **Form closed while cooldown audio is playing**: Audio playback must terminate cleanly without holding process handles or delaying application shutdown.
- **Triggering hotkey while Discord process is not detected**: The hotkey action behaves identically to clicking the button on screen: displays the status warning ("Discord is not running") and does not trigger countdown.
- **Rapid successive hotkey presses (key repeat / spamming)**: If the user holds down F1 or presses it multiple times within milliseconds, only the first valid press triggers the command; subsequent presses are filtered out by the active cooldown guard.
- **Switching between Mini Mode and Full Mode while cooldowns are active**: Countdown timers, button disabled/enabled states, and active cooldown progress must remain continuous and accurate across layout switches.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST register global system hotkeys for `F1` (Combo Hunt+Battle) and `F2` (Pray) upon startup, active across the entire desktop environment.
- **FR-002**: System MUST safely unregister all global hotkeys when the application closes or terminates.
- **FR-003**: System MUST verify the target action's cooldown state before dispatching hotkey commands: if the cooldown is active (> 0 seconds remaining), the hotkey press MUST be ignored without error or duplicate dispatch.
- **FR-004**: System MUST update the button labels on the user interface to display their respective hotkeys: "⚡ Combo Hunt+Battle [F1]" and "Pray [F2]".
- **FR-005**: System MUST provide an Audio Cue toggle button (displaying `🔊` when active and `🔇` when muted) on the title bar alongside existing header controls.
- **FR-006**: When Audio Cue is active, system MUST play an audio chime immediately when either "⚡ Combo Hunt+Battle" (15s) or "Pray" (300s) cooldown completes and reaches 0.
- **FR-007**: System MUST NOT play audio cues for any action buttons other than "⚡ Combo Hunt+Battle" and "Pray".
- **FR-008**: System MUST provide a Mini Mode toggle button on the title bar to switch between Normal Mode and Compact/Mini Mode.
- **FR-009**: In Mini Mode, system MUST resize the window to a compact height between 95px and 110px, hide navigation tabs and secondary button lists, and display a compact dual-button layout containing "⚡ Combo Hunt+Battle [F1]" and "Pray [F2]" side-by-side.
- **FR-010**: In Mini Mode, cooldown animations, countdown text, and click functionality of both primary buttons MUST remain fully operational and synchronized with hotkey triggers.
- **FR-011**: System MUST restore the original window size and layout when the user toggles out of Mini Mode.
- **FR-012**: System MUST adhere to the Discord Dark Mode design palette (#313338, #2B2D31, #1E1F22, #5865F2, #DA373C) across both Normal and Mini modes.

### Key Entities

- **GlobalHotkey**: Represents a registered system-wide key binding associated with an action identifier (e.g. `F1` -> `action_combo`, `F2` -> `cmd_pray`).
- **AudioCueConfig**: Represents user preference for sound feedback (Enabled/Disabled) and the target command IDs eligible for audio cues (`action_combo`, `cmd_pray`).
- **WindowDisplayMode**: Represents the visual layout state of the application (`Normal` with full tabs and groups vs. `Mini` with compact header and dual primary buttons).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Users can trigger Combo Hunt+Battle and Pray from any external application via F1/F2 in less than 100 milliseconds latency from keypress to Discord dispatch.
- **SC-002**: 100% of hotkey presses during active cooldowns are suppressed without duplicate messages or queue stacking.
- **SC-003**: Audio notification plays within 200 milliseconds of cooldown reaching zero when audio is enabled.
- **SC-004**: Switching between Normal Mode and Mini Mode completes instantaneously (< 50 milliseconds) with 0 layout distortion or timer drift.
- **SC-005**: Zero residual hotkey bindings remain in the Windows system after application exit.

## Assumptions

- Users have Windows sound enabled if they desire audio notifications; the audio cue uses standard system audio playback without external dependency on heavy multimedia engines.
- The default function keys F1 and F2 are available on standard Windows keyboards; if another game or software intercepts F1/F2 exclusively at driver level, the on-screen buttons remain fully functional as fallback.
- The two primary repetitive actions of OwO are the Hunt/Battle combo (every 15s) and Pray (every 300s); confining hotkeys and audio cues to these two actions prevents spam and preserves user sanity.
