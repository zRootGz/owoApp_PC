# Feature Specification: OwO Stream Deck

**Feature Branch**: `001-owo-stream-deck`

**Created**: 2026-11-16

**Status**: Draft

**Input**: User description: "Xây dựng một ứng dụng Desktop trên Windows tên là \"OwO Stream Deck\". Ứng dụng đóng vai trò là một bảng điều khiển giao diện nổi (UI Overlay) chứa các nút bấm trực quan để gửi lệnh cho bot OwO trên Discord mà không can thiệp vào API hay Token tài khoản."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - One-Click Command Dispatch to Discord Without Losing Focus or IME Corruption (Priority: P1)

As a Discord user playing the OwO mini-game, I want to click any command button on the Stream Deck overlay so that the corresponding command text and Enter keystroke are sent directly into my open Discord chat box without stealing my typing cursor or corrupting letters due to Vietnamese keyboard software (Unikey/EVKey).

**Why this priority**: This is the core functional capability of the entire application. If sending commands disrupts the active Discord chat focus, alters typed characters, or requires manual window re-focusing, the overlay fails its primary purpose.

**Independent Test**: Open Discord with the text input focused in a bot channel, click the "Hunt" button on the overlay. Verify that `owoh` is immediately submitted to Discord, the response appears, Discord's typing cursor remains active, and characters are never altered into Vietnamese accented characters (e.g., `ơ`, `ô`).

**Acceptance Scenarios**:

1. **Given** the Discord chat window is open and the message input box is focused, **When** the user clicks any single command button (such as "Hunt"), **Then** the exact command string `owoh` followed by an Enter key action is sent into the Discord chat box.
2. **Given** a Vietnamese keyboard input engine (Unikey or EVKey in Telex or VNI mode) is active on the operating system, **When** the user clicks any command containing vowels or consonant combinations (such as `owoh`, `owopray`, `owoinv`), **Then** the exact raw command string is delivered without accidental character composition, accent substitution, or missing characters.
3. **Given** the Discord chat input is focused, **When** the user clicks a command button on the overlay, **Then** keyboard focus remains continuously in Discord's chat input without the overlay stealing active focus or requiring an extra click to return to typing.

---

### User Story 2 - Independent Cooldown Timers and Global Reset (Priority: P1)

As a player, I want each command button to visually display an active countdown timer corresponding to its game cooldown and remain locked until ready, with an option to instantly reset all cooldowns if needed.

**Why this priority**: OwO bot enforces strict rate limits. Spamming commands during cooldown triggers bot warnings and temp-bans. Visual countdowns and locked states keep the user informed and prevent accidental spam.

**Independent Test**: Click "Hunt" (15s cooldown). Observe the button immediately locking, dimming, and displaying "Hunt (15s)", counting down to 0s before returning to its clickable state. Click multiple buttons and then click "Reset All Cooldowns" to verify all buttons unlock simultaneously.

**Acceptance Scenarios**:

1. **Given** a button is in an idle, clickable state, **When** the user clicks the button, **Then** the command is dispatched and the button immediately enters a disabled cooldown state, darkens visually, and displays the remaining seconds (e.g., "Hunt (15s)").
2. **Given** a button is currently cooling down, **When** the countdown decreases each second and reaches zero, **Then** the button automatically unlocks, returns to its standard active color, and restores its default label.
3. **Given** one or more buttons are in a cooling down state, **When** the user clicks the "Reset All Cooldowns" button, **Then** all running cooldown timers are immediately cancelled and every button returns to the unlocked, ready state.

---

### User Story 3 - Multi-Step Automated Sequence (Combo Hunt + Battle) (Priority: P2)

As a grinding player, I want a single "Combo Hunt+Battle" button that automatically sends the hunt command, waits 1.2 seconds, and then sends the battle command so that I can perform my primary farming cycle in one mouse click.

**Why this priority**: Hunting (`owoh`) and Battling (`owob`) are the most frequent combined repetitive actions. Enforcing an automated 1.2-second gap between them prevents bot command collision and saves repetitive manual clicking.

**Independent Test**: Click the "Combo Hunt+Battle" button once. Observe `owoh` being sent to Discord immediately, followed 1.2 seconds later by `owob`, followed by a 15-second cooldown on the combo button.

**Acceptance Scenarios**:

1. **Given** the "Combo Hunt+Battle" button is available, **When** the user clicks it, **Then** `owoh` is immediately sent to Discord, the system waits 1.2 seconds, `owob` is sent to Discord, and the combo button locks for 15 seconds.
2. **Given** a combo sequence is actively running during its 1.2-second wait interval, **When** the user clicks the combo button again, **Then** the duplicate input is ignored and does not interrupt or restart the in-progress sequence.

---

### User Story 4 - Compact, Always-On-Top Overlay Window (Priority: P2)

As a desktop user, I want the Stream Deck window to float compactly on top of my desktop alongside Discord and be easily moved by mouse dragging so that it does not obscure my game view.

**Why this priority**: The user needs simultaneous visibility of Discord's responses (loot, exp, bot feedback) and the Stream Deck buttons without having to constantly switch windows using Alt+Tab.

**Independent Test**: Position the Stream Deck window next to Discord. Click inside Discord and other desktop windows. Confirm the Stream Deck remains floating visibly above them and can be dragged smoothly to any screen position.

**Acceptance Scenarios**:

1. **Given** the application is launched, **When** rendered on screen, **Then** the window defaults to a compact desktop footprint (approximately 360px width by 480px height).
2. **Given** the application window is visible, **When** the user clicks or types in Discord or any other background application, **Then** the Stream Deck window remains in the foreground ("Always on Top") without being hidden behind other windows.
3. **Given** the user wants to adjust window position, **When** the user clicks and drags the header/drag region with the mouse, **Then** the window follows the mouse movement smoothly and stays in the released position.

---

### User Story 5 - Categorized Visual Groups and Extensible Command Configuration (Priority: P3)

As a user or bot player, I want all commands organized into 3 clear functional categories with Discord Dark Mode styling, and I want the command list to be defined separately from the UI code so that commands can be added, updated, or removed easily.

**Why this priority**: Clear visual hierarchy speeds up button discovery during rapid play. Decoupling command definitions from the layout allows the application to adapt to bot command updates or user preferences without redesigning the interface.

**Independent Test**: Inspect the application interface to confirm 3 distinct sections (Farm chính, Quản lý & Kho đồ, Tiện ích nhanh) styled with dark slate/gray Discord aesthetics. Modify an entry in the command configuration file and verify the UI reflects the change upon reload.

**Acceptance Scenarios**:

1. **Given** the application interface, **When** displayed, **Then** buttons are partitioned into three distinct visual sections:
   - **Nhóm Farm chính**: Hunt (`owoh`, 15s), Battle (`owob`, 15s), Combo Hunt+Battle (`owoh` + 1.2s delay + `owob`, 15s), Pray (`owopray`, 300s), Curse (`owocurse`, 300s).
   - **Nhóm Quản lý & Kho đồ**: Zoo (`owozoo`, 10s), Inventory (`owoinv`, 5s), Cash (`owocash`, 5s), Quest (`owoquest`, 5s), Checklist (`owocl`, 5s), Daily (`owodaily`, 10s).
   - **Nhóm Tiện ích nhanh**: Sell All (`owosell all`, 5s), Sacrifice All (`owosac all`, 5s), Open Lootbox (`owolb all`, 5s), Open Weapon Crate (`owowc all`, 5s).
2. **Given** the visual appearance, **When** rendered, **Then** the UI adheres to a Discord Dark Mode theme with a dark background, crisp white typography, and distinct visual feedback for hover, active, and disabled/cooldown states.
3. **Given** a separated command definition data source, **When** a user adjusts an existing cooldown duration, command string, or adds a new command item, **Then** the application dynamically loads and renders the updated commands into the appropriate group.

---

### Edge Cases

- **Discord Client Not Open or Not Found**: If Discord is minimized to the system tray, closed, or running without an accessible chat pane, the application must visually notify the user (e.g., status banner "Discord chat not detected") and suppress sending keystrokes into unintended active desktop windows (e.g., text editors, browser address bars).
- **Rapid Double-Clicking / Button Mashing**: If a user clicks a button multiple times within milliseconds, the system must register only the first click, immediately transition the button to the locked cooldown state, and discard subsequent clicks.
- **Vietnamese Typing Engine Active (Unikey/EVKey)**: Key combinations like `owoh` or `owoinv` could trigger Telex vowel modifications (e.g., `w` turning into `ư` or modifying `o` to `ơ`). The injection mechanism must bypass keyboard character hook interpretation to ensure the transmitted string is 100% identical to the defined command text.
- **Cooldown Reset During Active Combo Delay**: If the user clicks "Reset All Cooldowns" while the 1.2-second wait between Hunt and Battle is executing, the running timer sequence must cleanly terminate or reset without locking or desynchronizing future clicks.
- **Multi-Monitor and Display Scaling**: When the user drags the overlay across monitors with different DPI scalings (e.g., 100% to 150%), the window dimensions and font rendering must remain sharp and proportional.
- **Loss of Discord Focus Prior to Click**: If the user previously clicked an unrelated window (such as a browser) before clicking a Stream Deck button, the application must safely redirect or restore text injection to the target Discord chat window without dumping commands into the unrelated application.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The application MUST operate as a desktop overlay window on Windows with an "Always on Top" property that maintains visibility above all standard applications.
- **FR-002**: The application window MUST support user repositioning via mouse drag on the title bar or drag zone.
- **FR-003**: The application window MUST render in a compact form factor with default dimensions of approximately 360px in width and 480px in height.
- **FR-004**: The application MUST NOT use Discord bot tokens, user tokens, or private Discord HTTP/Gateway APIs; it MUST operate exclusively at the client user interface level.
- **FR-005**: When a command button is clicked, the application MUST automatically send the command's designated text string followed by an Enter submission to the Discord chat input.
- **FR-006**: The text submission mechanism MUST preserve the active cursor and focus inside the Discord chat box without transferring keyboard focus away to the Stream Deck window.
- **FR-007**: The text injection MUST NOT be corrupted by active Vietnamese keyboard software (such as Unikey or EVKey in Telex or VNI modes), guaranteeing 100% verbatim command transmission.
- **FR-008**: Each command button MUST maintain an independent countdown timer corresponding to its configured cooldown duration in seconds.
- **FR-009**: While a cooldown is active, the associated button MUST be disabled against further clicks, visually dimmed, and display the remaining seconds countdown in its label (e.g., `Hunt (14s)`).
- **FR-010**: When a button's cooldown counter reaches 0 seconds, the button MUST automatically re-enable its interactive state, restore its standard label, and return to default styling.
- **FR-011**: The application MUST provide a prominent "Reset All Cooldowns" control that cancels all running countdown timers and unlocks all buttons immediately.
- **FR-012**: The application MUST provide a dedicated "Combo Hunt+Battle" button that dispatches `owoh` + Enter, waits exactly 1.2 seconds, dispatches `owob` + Enter, and enters a 15-second cooldown.
- **FR-013**: The application interface MUST strictly follow a Discord Dark Mode design palette, including dark background tones, crisp high-contrast white text, and distinct visual states for normal, hover, active, and cooling-down buttons.
- **FR-014**: The application MUST organize command buttons into three distinct, labeled visual groups:
  1. **Nhóm Farm chính**: Hunt (`owoh`, 15s), Battle (`owob`, 15s), Combo Hunt+Battle (1.2s delay, 15s), Pray (`owopray`, 300s), Curse (`owocurse`, 300s).
  2. **Nhóm Quản lý & Kho đồ**: Zoo (`owozoo`, 10s), Inventory (`owoinv`, 5s), Cash (`owocash`, 5s), Quest (`owoquest`, 5s), Checklist (`owocl`, 5s), Daily (`owodaily`, 10s).
  3. **Nhóm Tiện ích nhanh**: Sell All (`owosell all`, 5s), Sacrifice All (`owosac all`, 5s), Open Lootbox (`owolb all`, 5s), Open Weapon Crate (`owowc all`, 5s).
- **FR-015**: Command metadata (button name, command string, cooldown seconds, group assignment, sequence configuration) MUST be stored in a decoupled, structured data definition, allowing buttons to be added, modified, or removed without altering UI layout code.
- **FR-016**: The application MUST verify Discord client availability prior to command dispatch, displaying a non-disruptive visual warning if the Discord chat target cannot be detected.

### Key Entities *(include if feature involves data)*

- **Command Button Item**: Represents an individual executable action. Contains attributes: `id` (unique identifier), `label` (display text), `command_text` (exact string to inject), `cooldown_seconds` (countdown duration), `group_id` (category association), and optional `sequence_steps` (for multi-step delays like combo).
- **Command Category Group**: Represents a visual section of related buttons. Contains attributes: `id` (unique identifier), `title` (localized display name, e.g., "Nhóm Farm chính"), `display_order` (numeric sort position), and `items` (ordered list of Command Button Items).
- **Cooldown Runtime State**: Tracks the dynamic state of an individual button during application runtime. Contains attributes: `command_id`, `remaining_seconds`, `is_locked`, and active countdown timer reference.
- **Target Discord Window State**: Tracks the connection and focus state of the Discord client on Windows. Contains attributes: `is_detected`, `window_handle_available`, and `last_dispatched_timestamp`.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of dispatched commands arrive in Discord with exact matching characters and zero IME accent corruptions (0% rate of unintended letters such as `ơ`, `ô`, or dropped characters).
- **SC-002**: Discord message input retains active typing focus within 50 milliseconds of clicking any overlay button, allowing uninterrupted manual chat typing.
- **SC-003**: Cooldown countdowns update accurately once per second with timing drift strictly under 100 milliseconds per minute.
- **SC-004**: Execution of the Combo Hunt+Battle sequence reliably spaces the two commands by 1.2 seconds (±50ms), eliminating bot collision warnings.
- **SC-005**: 100% of active cooldowns are reset and buttons re-enabled within 100 milliseconds of clicking "Reset All Cooldowns".
- **SC-006**: The overlay window remains floating above other applications on 100% of window focus switches until explicitly closed or minimized by the user.
- **SC-007**: A non-technical user can add or edit a command entry in the decoupled data definition file in under 2 minutes.

## Assumptions

- **Target Operating System**: The application is designed specifically for Windows 10 and Windows 11 (64-bit).
- **Discord Client Target**: The primary target is the official Discord desktop client application installed and running on Windows.
- **Safe Automation Principle**: The application strictly avoids Discord bot tokens, account tokens, or direct Discord API network calls. It operates purely as an assistive desktop interface sending standard keyboard/clipboard input events to the user's active Discord window.
- **Decoupled Data Architecture**: Command definitions are stored in a human-readable structured data format (such as JSON or YAML) alongside the application, allowing painless customization without recompilation.
- **Language and Display**: The user interface uses Vietnamese for group titles, control buttons, and status messages, while command strings remain standard OwO bot syntax.
