# Feature Specification: Team Manager (Quản lý Team)

**Feature Branch**: `002-team-manager`

**Created**: 2026-11-16

**Status**: Draft

**Input**: User description: "Mở rộng ứng dụng \"OwO Stream Deck\" bằng cách thêm một Tab hoặc Panel mới mang tên \"Quản lý Team\" (Team Manager) với phong cách Discord Dark Mode đồng bộ với giao diện hiện tại. Yêu cầu tính năng: 1. Giao diện 3 ô đội hình (3-Slot Team Builder)... 2. Lưu trữ Đội hình mẫu (Team Presets)... 3. Nút kiểm tra nhanh..."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - 3-Slot Team Configuration and Automated Deployment (Priority: P1) 🎯 MVP

As an OwO battle player, I want to configure my 3-member team (Tanker, Damage, Support) with animal names and optional weapon IDs, and click a single "Trang bị toàn bộ Team" (Deploy Team) button so that all team assembly and equipment commands are automatically dispatched sequentially into Discord with safe 1.5-second pauses without manual typing.

**Why this priority**: Configuring a 3-pet battle team with weapons requires typing up to 6 verbose Discord commands (`owot add ...`, `owo equip ...`). Automating this in a single click with rate-limit safety saves significant repetitive effort and eliminates typos during battle setup.

**Independent Test**: Enter animal names in Slot 1 (Tanker) and Slot 2 (Damage) with weapon IDs, and enter an animal name in Slot 3 (Support) without a weapon ID. Click "Trang bị toàn bộ Team". Verify Discord receives `owot add <slot1_pet>`, 1.5s delay, `owo equip <weapon1> <slot1_pet>`, 1.5s delay, `owot add <slot2_pet>`, 1.5s delay, `owo equip <weapon2> <slot2_pet>`, 1.5s delay, `owot add <slot3_pet>`, without sending an empty equip command for Slot 3, and without focus loss or IME character distortion.

**Acceptance Scenarios**:

1. **Given** the user has entered animal names and weapon IDs across one or more slots, **When** the user clicks "Trang bị toàn bộ Team", **Then** the application dispatches `owot add <animal>` for each populated slot and `owo equip <weapon_id> <animal>` for each slot with a non-empty weapon ID, spacing each command by exactly 1.5 seconds.
2. **Given** a slot has an animal name entered but the weapon ID field is blank, **When** the deployment sequence executes, **Then** `owot add <animal>` is sent for that slot, and the equipment step for that slot is cleanly omitted without error.
3. **Given** a slot is completely empty (no animal name), **When** the deployment sequence executes, **Then** that slot is skipped and deployment continues for the remaining populated slots.
4. **Given** all 3 slots have empty animal names, **When** the user clicks "Trang bị toàn bộ Team", **Then** the system displays a non-disruptive warning (e.g., "Vui lòng nhập ít nhất một thú nuôi!") on the status bar and dispatches zero commands.
5. **Given** a deployment sequence is currently in progress, **When** the user clicks "Trang bị toàn bộ Team" again, **Then** the second click is ignored to prevent command collision.

---

### User Story 2 - Team Presets Persistence and Quick Switching (Priority: P1)

As a strategic player, I want to save my current 3-slot team configuration under custom preset names (such as "Team Chính", "Team Cày Quest") in a local configuration file and switch between them using a dropdown list, so that I can instantly recall and equip different team setups for different activities.

**Why this priority**: Players frequently rotate between different pet teams depending on whether they are doing high-level dungeons, grinding quests, or testing new pet synergies. Saving and switching presets eliminates repetitive re-entry.

**Independent Test**: Fill all 3 slots with test names and weapon IDs, type preset name "Team Boss", and click "Lưu Preset". Switch dropdown to a different preset, then select "Team Boss" again; verify all 3 slots immediately restore the exact saved pet names and weapon IDs.

**Acceptance Scenarios**:

1. **Given** the user has configured the 3 slot fields and typed a preset name into the preset name field, **When** the user clicks "Lưu Preset", **Then** the team preset is saved into `teams.json`, and the preset name appears in the preset selection dropdown.
2. **Given** one or more presets exist in `teams.json`, **When** the user selects a preset from the dropdown list, **Then** all 3 slots are immediately populated with the saved animal names and weapon IDs.
3. **Given** a preset is already selected, **When** the user updates slot fields and clicks "Lưu Preset" with the same name, **Then** the existing preset in `teams.json` is overwritten with the updated values.
4. **Given** the application is launched, **When** the Team Manager view initializes, **Then** all saved presets from `teams.json` are loaded into the dropdown, and the first preset (or last used preset) is auto-populated into the 3 slots.

---

### User Story 3 - Quick Team & Inventory Inspection Shortcuts (Priority: P2)

As an active player, I want quick inspection buttons (`Xem Team`, `Kho Vũ Khí`, `Kho Thú`) at the top of the Team Manager tab to quickly check my current lineup (`owot`), weapon catalog (`owow`), and zoo roster (`owozoo`) before deciding which team to configure.

**Why this priority**: Before configuring or equipping a team, players must verify which weapons they own and which pets are available in their zoo. Having dedicated quick buttons avoids switching back to Discord or the main command board.

**Independent Test**: In the Team Manager view, click "Xem Team"; verify `owot` is submitted to Discord immediately. Click "Kho Vũ Khí"; verify `owow` is submitted. Click "Kho Thú"; verify `owozoo` is submitted. Verify each button locks for a brief cooldown (e.g., 5s).

**Acceptance Scenarios**:

1. **Given** the Team Manager panel is active, **When** the user clicks "Xem Team", **Then** `owot` + Enter is sent to Discord.
2. **Given** the Team Manager panel is active, **When** the user clicks "Kho Vũ Khí", **Then** `owow` + Enter is sent to Discord.
3. **Given** the Team Manager panel is active, **When** the user clicks "Kho Thú", **Then** `owozoo` + Enter is sent to Discord.
4. **Given** any of the three inspection buttons is clicked, **Then** the clicked button enters a 5-second cooldown with visual countdown feedback to prevent Discord rate-limiting.

---

### User Story 4 - Seamless Tabbed Overlay Navigation in Discord Dark Mode (Priority: P2)

As a desktop user, I want to switch between the primary "Lệnh Nhanh" (Stream Deck) board and the "Quản lý Team" panel smoothly within the same compact Always-on-Top Discord Dark Themed window, without opening separate windows.

**Why this priority**: Maintaining a single compact overlay window keeps the screen clean and ensures the user has full command of both farming shortcuts and team management in one unified tool.

**Independent Test**: Click the tab buttons in the header ("🎮 Lệnh Nhanh" and "👥 Quản lý Team"); verify the main body swaps views instantly without window resizing, flickering, or losing window drag functionality.

**Acceptance Scenarios**:

1. **Given** the application window, **When** the user clicks the "👥 Quản lý Team" tab selector, **Then** the content area switches to the Team Manager panel while preserving the header, status bar, and Always-on-Top property.
2. **Given** the Team Manager view is displayed, **When** the user clicks the "🎮 Lệnh Nhanh" tab selector, **Then** the content area restores the 3 command groups and 15 command buttons with their active cooldown timers intact.
3. **Given** the Team Manager UI, When rendered, Then all input boxes, labels, cards, and buttons conform strictly to the Discord Dark Mode color scheme.

---

### Edge Cases

- **Weapon ID Format Inconsistencies**: Users might enter weapon IDs with prefixes like `#123` or spaces like ` 456 `. The system must automatically sanitize and trim the weapon ID so that only clean identifiers are injected into `owo equip <weapon_id> <animal>`.
- **Discord Window Not Detected During Deployment**: If Discord is closed or loses focus mid-sequence (e.g. during the 1.5s delay between commands 2 and 3), the sequence must halt safely, update the status bar to `🔴 Discord bị ngắt kết nối trong khi trang bị!`, and re-enable the "Deploy Team" button.
- **Accidental Multiple Clicks on Deploy Button**: While the 1.5s-delayed deployment sequence is actively running, the "Deploy Team" button must be disabled and visually show remaining command count (e.g., `Đang trang bị (3/5)...`).
- **Blank or Duplicate Preset Names**: If a user attempts to save a preset without entering a name, the application displays an inline validation message `Vui lòng nhập tên Đội hình!`.
- **Long Animal Names**: Animal names that exceed standard length must be handled cleanly within the slot cards without breaking the layout.
- **Special Characters in Inputs**: Non-alphanumeric characters that could cause Discord macro injection (e.g., newline characters, quotation marks) must be stripped from animal names and weapon IDs.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The application MUST provide tabbed navigation allowing users to switch between the "Lệnh Nhanh" (Stream Deck) panel and the "Quản lý Team" (Team Manager) panel within the same window.
- **FR-002**: Switching between tabs MUST NOT reset running cooldown timers on the Stream Deck panel or discard unsaved text inputs on the Team Manager panel.
- **FR-003**: The Team Manager panel MUST render three dedicated slot cards representing the three battle team roles:
  - **Slot 1**: Tanker
  - **Slot 2**: Damage (Sát thương)
  - **Slot 3**: Support (Hỗ trợ)
- **FR-004**: Each of the three slot cards MUST provide two input text boxes:
  - **Tên thú (Animal Name)**: Text field for the pet's name or keyword.
  - **Mã ID Vũ khí (Weapon ID)**: Text field for the weapon ID (optional, can be empty).
- **FR-005**: The Team Manager panel MUST provide a prominent "Trang bị toàn bộ Team" (Deploy Team) button.
- **FR-006**: When "Deploy Team" is clicked, the system MUST validate that at least one slot contains an animal name. If no slots contain animal names, the action MUST be cancelled with a user alert.
- **FR-007**: When executing "Deploy Team", the application MUST sequentially send:
  - For each slot with a non-empty animal name: `owot add <animal_name>` + Enter
  - For each slot with both animal name and weapon ID: `owo equip <weapon_id> <animal_name>` + Enter
- **FR-008**: The system MUST enforce a minimum delay of exactly 1.5 seconds (1500 milliseconds) between every dispatched command during the team deployment sequence to prevent bot anti-spam penalties.
- **FR-009**: While the team deployment sequence is running, the "Deploy Team" button MUST be locked against duplicate clicks and visually display its progress (e.g., `Đang trang bị (2/4)...`).
- **FR-010**: The Team Manager MUST support persisting named team presets (including preset name and all 3 slot definitions) into a local `teams.json` file.
- **FR-011**: If `teams.json` does not exist on initial run, the application MUST automatically generate a default file containing at least one starter preset (e.g., "Team Mặc Định").
- **FR-012**: The Team Manager MUST provide a dropdown (ComboBox) of all saved presets. Selecting a preset from the dropdown MUST automatically populate all 3 slot cards with the saved values.
- **FR-013**: The Team Manager MUST provide a "Lưu Đội hình" (Save Preset) action button that saves the current slot inputs under the entered preset name into `teams.json` and updates the dropdown list.
- **FR-014**: The Team Manager MUST include three quick inspection buttons at the top of the panel:
  - `Xem Team` (sends `owot` + Enter)
  - `Kho Vũ Khí` (sends `owow` + Enter)
  - `Kho Thú` (sends `owozoo` + Enter)
- **FR-015**: Each quick inspection button MUST have an independent cooldown timer of 5 seconds, displaying the countdown in seconds and disabling the button while cooling down.
- **FR-016**: All command dispatches from the Team Manager MUST preserve Discord window focus, prevent window activation, and be immune to Vietnamese IME (Unikey/EVKey) character distortion.
- **FR-017**: The Team Manager UI MUST match the Discord Dark Mode styling: primary background `#313338`, card background `#2B2D31`, input background `#1E1F22` with high-contrast text `#FFFFFF` and muted placeholder `#949BA4`.

### Key Entities *(include if feature involves data)*

- **Team Slot Configuration**: Represents a single position in the team. Attributes: `slot_number` (1, 2, 3), `role` ("Tanker", "Damage", "Support"), `animal_name` (string), `weapon_id` (optional string).
- **Team Preset**: Represents a named team setup. Attributes: `id` (unique string/GUID), `name` (display name, e.g., "Team Chính"), `slots` (list of 3 Team Slot Configurations), `created_at` (timestamp), `updated_at` (timestamp).
- **Team Preset Storage (`teams.json`)**: Persistent configuration holding `presets` (list of Team Preset) and `active_preset_id` (string).
- **Deployment Sequence State**: Runtime state managing an active multi-command deployment. Attributes: `is_deploying` (bool), `current_step` (int), `total_steps` (int), `cancellation_token` (CTS reference).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of dispatched team commands arrive in Discord with exact formatting (`owot add <pet>`, `owo equip <weapon> <pet>`) and 0% IME character distortion.
- **SC-002**: Commands within the "Deploy Team" sequence maintain an inter-command interval of 1.5 seconds (±50ms), producing zero Discord command collision warnings.
- **SC-003**: Selecting a saved preset from the dropdown auto-populates all 6 input fields across the 3 slots in under 50 milliseconds.
- **SC-004**: Saving a preset writes to `teams.json` and refreshes the preset dropdown list in under 100 milliseconds without application restart.
- **SC-005**: Switching between the "Lệnh Nhanh" tab and "Quản lý Team" tab occurs in under 30 milliseconds with zero layout flickering or displacement.
- **SC-006**: 100% of deployment sequences can be aborted instantly if the user closes Discord or clicks Reset.

## Assumptions

- **Target Operating System**: Windows 10/11 64-bit, running alongside the official Discord Desktop client.
- **Discord Bot Syntax**: Follows standard OwO bot commands for team assembly (`owot add <name>`, `owot`, `owow`, `owozoo`, `owo equip <weapon_id> <name>`).
- **Data Persistence**: Presets are saved in human-readable JSON format (`teams.json`) in the application directory alongside `commands.json`.
- **Slot Capacity**: Exactly 3 slots per team, matching OwO bot's maximum team size.
- **Safe Inter-Command Delay**: 1.5 seconds is the optimal delay for avoiding bot flood detection during multi-command sequences.
