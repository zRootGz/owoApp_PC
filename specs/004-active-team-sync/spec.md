# Feature Specification: Full Zoo Recognition & Active Battle Team Sync

**Feature Branch**: `004-active-team-sync`

**Created**: 2026-11-17

**Status**: Draft

**Input**: User description: "Nâng cấp tính năng Quản lý Team và Bộ đọc Clipboard của ứng dụng OwO Stream Deck để đồng bộ đầy đủ toàn bộ kho thú (kể cả thú số lượng 000 và bậc Gem) và cho phép nhập/quản lý trực tiếp Đội hình hiện tại từ Discord..."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Full Zoo Synchronization with Zero-Count & Gem-Tier Animals (Priority: P1) 🎯 MVP

As a player synchronizing my OwO Zoo, I want the clipboard parser to detect every unlocked animal in my collection—including zero-count species (e.g. `unicorn: 000`, `snowman2: 000`, or `:unicorn:⁰⁰⁰`) and special rarities using animated emojis (such as Gem tier `<a:gem:...>` and `<a:gcamel:...>⁰⁰¹`)—while skipping locked placeholder slots (`question`), so that all my unlocked animals are saved into `inventory.json` and available in the team builder dropdowns.

**Why this priority**: Unlocked animals with zero count or gem tier are currently missed or discarded, preventing players from selecting their complete collection in team presets.

**Independent Test**: Copy an `owozoo` text snippet containing standard pets, Gem tier pets (`<a:gem:...> <a:gcamel:...>⁰⁰¹`), zero-count pets (`unicorn: 000`), and locked placeholders (`question`). Click "📥 Đồng bộ Clipboard". Verify all valid unlocked pets appear in `inventory.json` and in the Animal dropdowns, while `question` is excluded.

**Acceptance Scenarios**:

1. **Given** clipboard text containing `:unicorn:⁰⁰⁰` or `unicorn: 000` or `<:unicorn:123> 0`, **When** parsed, **Then** `unicorn` is saved in `inventory.json` with count `0` and appears as an option in all Animal ComboBoxes.
2. **Given** animated Discord emotes such as `<a:gem:123>` or `<a:gcamel:456>⁰⁰¹`, **When** parsed, **Then** `gcamel` is recognized with count `1`, properly handling the animated emote prefix (`<a:...>`).
3. **Given** locked slot placeholders (`:question:`, `question: 0`, `<:question:123>`), **When** parsed, **Then** the token `question` is completely ignored and never stored as a pet.

---

### User Story 2 - Synchronize & Populate Current Battle Team from Discord (`owot`) (Priority: P1)

As a player managing my battle team, when I copy the output of my current team view (`owot` or `owo team`) from Discord and sync the clipboard, I want the application to automatically parse the 3 active pets and any attached weapon IDs, store them in `ActiveTeam` in `inventory.json`, and immediately populate Slot 1, Slot 2, and Slot 3 on the Team Manager tab.

**Why this priority**: Eliminates repetitive manual data entry when syncing existing teams from Discord into the desktop tool.

**Independent Test**: Copy a Discord `owot` response showing Tanker: `tiger2`, Damage: `whale` with weapon `G7UM0G`, Support: `cow`. Click "📥 Đồng bộ Clipboard". Verify Slot 1, Slot 2, and Slot 3 on the Team Manager tab automatically update to `tiger2`, `whale` + `G7UM0G`, and `cow`.

**Acceptance Scenarios**:

1. **Given** copied text from `owot` / `owo team`, **When** parsed by the clipboard service, **Then** the 3 animals (and any weapon IDs) are extracted and saved into `ActiveTeam` in `inventory.json`.
2. **Given** successful team parsing, **When** viewing the Team Manager tab, **Then** the ComboBoxes for Slot 1, Slot 2, and Slot 3 immediately reflect the synced animals and weapons.
3. **Given** weapons are equipped to team members in `owot`, **When** parsed, **Then** the weapon ComboBox for that slot selects the corresponding weapon ID from inventory.

---

### User Story 3 - Per-Slot Quick Remove Button ("Gỡ" / `✕`) (Priority: P2)

As a player adjusting my team lineup, I want a dedicated quick remove button ("Gỡ" / `✕`) on each of the 3 Slot cards (Slot 1, Slot 2, Slot 3), so that clicking it immediately sends `owo team remove <tên_thú>` to Discord for only that slot's pet and clears the slot in the UI.

**Why this priority**: Gives players instant, single-click control to remove or replace a single pet without having to wipe the entire 3-pet team.

**Independent Test**: Configure or sync `tiger2` into Slot 1. Click the `✕` button on Slot 1. Verify `owo team remove tiger2` is sent to Discord, Slot 1 inputs are cleared, and a status message confirms removal.

**Acceptance Scenarios**:

1. **Given** Slot 1 has animal `tiger2`, **When** the user clicks the `✕` button on Slot 1, **Then** the application dispatches `owo team remove tiger2` to Discord.
2. **Given** the command is dispatched, **When** completed, **Then** Slot 1 animal and weapon ComboBoxes reset to empty and status bar displays confirmation.
3. **Given** a slot card has no animal selected, **When** the user clicks `✕`, **Then** the application shows a helpful reminder that the slot is already empty.

---

### User Story 4 - Smart Full Team Clear ("Gỡ Team cũ") from Active Team (Priority: P2)

As a player clearing my battle team, when I click "🗑️ Gỡ Team cũ" (Clear Team), I want the application to automatically read the 3 pets from `ActiveTeam` (falling back to current slot inputs if not yet synced) and dispatch sequential `owo team remove <tên_thú>` commands with the configured safe delay (2.5s / 5s) to completely clear the battle team on Discord.

**Why this priority**: Clears existing battle pets on Discord to prevent "Team is full" errors prior to deploying a new preset.

**Independent Test**: Sync an active team (`tiger2`, `whale`, `cow`). Click "🗑️ Gỡ Team cũ". Verify Discord receives `owo team remove tiger2`, waits the safe delay, `owo team remove whale`, waits the safe delay, and `owo team remove cow`.

**Acceptance Scenarios**:

1. **Given** active pets saved in `ActiveTeam` or entered in the 3 slot cards, **When** the user clicks "🗑️ Gỡ Team cũ", **Then** the application generates a sequential queue of `owo team remove <animal>` commands for all non-empty pets.
2. **Given** each command in the queue, **When** sent, **Then** the application waits the configured safe delay (2.5s - 5s) between commands to comply with OwO anti-flood limits.
3. **Given** no active animals exist in `ActiveTeam` or the slot cards, **When** clicked, **Then** a friendly warning notifies the user that no pets are present to remove.

---

### Edge Cases

- **Pets with 0 or 000 count**: Input strings containing `unicorn: 000`, `unicorn: 0`, `:unicorn:⁰⁰⁰`, or `unicorn x0` are parsed as integer `0` and saved in `inventory.json`.
- **Animated Emojis (`<a:...>`)**: The parser handles `<a:emoji_name:id>` identically to `<:emoji_name:id>`, stripping the `a:` animation indicator without corrupting the pet name.
- **Gem Tier & Special Rarity Headers**: Emotes like `<a:gem:...>`, `<:fabled:...>`, `<:patreon:...>` at line starts are treated as category headers and never captured as pet names.
- **Locked/Placeholder Slots (`question`)**: Keyword `question` or `?` in zoo output is filtered out and never added to `inventory.json`.
- **Discord Team Output Variations**: `owot` and `owo team` responses with markdown bold/brackets/emotes (e.g. `Slot 1: **tiger2**`, `1. cow [G7UM0G]`, `Tank: wolf`) are normalized and extracted reliably.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Zoo parser MUST capture all unlocked animal names, including species with quantity `0`, `00`, or `000` (superscript `⁰⁰⁰` or standard digits).
- **FR-002**: The parser MUST filter out placeholder and locked slots (`question`, `?`).
- **FR-003**: The parser MUST support Discord animated emojis with `<a:name:id>` syntax in addition to standard `<:name:id>` and native emojis.
- **FR-004**: The Clipboard Parser MUST recognize `owot` / `owo team` battle team view output and extract up to 3 slot animals (and weapon IDs if present).
- **FR-005**: The data model MUST store `ActiveTeam` representing the current live battle team in `inventory.json`.
- **FR-006**: When `owot` is synchronized, the UI MUST automatically populate the extracted animals and weapons into Slot 1, Slot 2, and Slot 3 of `TeamManagerControl`.
- **FR-007**: Each Slot Card (Slot 1, Slot 2, Slot 3) MUST have an individual quick remove button ("Gỡ" / `✕`) that dispatches `owo team remove <animal>`.
- **FR-008**: The "🗑️ Gỡ Team cũ" button MUST read the 3 active animals from `ActiveTeam` (falling back to current slot controls) and sequentially dispatch `owo team remove <animal>` with the configured safe delay.
- **FR-009**: The Animal dropdown ComboBoxes MUST list all unlocked pets stored in `inventory.json`, sorted alphabetically, enabling selection even for count 0 pets.

### Key Entities

- **PetItem**: Represents a pet in the player's zoo. Attributes: `Name` (string, unique key), `Count` (integer >= 0), `BattleCount` (integer >= 0), `LastSeen` (timestamp).
- **ActiveTeam**: Represents the current battle team in Discord. Attributes: `Slot1` (`AnimalName`, `WeaponId`), `Slot2` (`AnimalName`, `WeaponId`), `Slot3` (`AnimalName`, `WeaponId`), `LastUpdated` (timestamp).
- **InventoryData**: Root inventory structure. Contains `Pets` (`List<PetItem>`), `Weapons` (`List<WeaponItem>`), `Items` (`List<InventoryItem>`), `ActiveTeam` (`ActiveTeamConfig?`), and `LastSync` (timestamp).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of unlocked animal species present in `owozoo` output (including 0-count and Gem-tier pets) are successfully extracted into `inventory.json`.
- **SC-002**: 0 placeholder tokens (`question`) are stored as pets in `inventory.json`.
- **SC-003**: Synchronizing an `owot` clipboard snippet populates all 3 slot cards on `TeamManagerControl` in under 1 second without manual typing.
- **SC-004**: Clicking quick remove on any slot dispatches `owo team remove <animal>` with 100% command syntax accuracy into Discord.
- **SC-005**: Full team clear executes sequential `owo team remove <animal>` with safe delays between each command, preventing flood/spam penalties.

## Assumptions

- Target environment is Windows 10/11 running the OwOStreamDeck .NET 8 WinForms application.
- Discord desktop client is open and accessible via Windows handles when dispatching commands.
- The user copies raw Discord message text using Ctrl+C from OwO bot responses.
