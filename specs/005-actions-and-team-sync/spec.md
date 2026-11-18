# Feature Specification: Quick Actions Optimization, Command Expansions, and Realistic Team Sync

**Feature Branch**: `005-actions-and-team-sync`  
**Created**: 2026-11-17  
**Status**: Draft  
**Input**: User description: "Nâng cấp và tối ưu hóa ứng dụng OwO Stream Deck: 1. Loại bỏ kiểm tra trước ở Sell/Sac/Open Lootbox/Crate. 2. Bổ sung nhóm Huntbot (Autohunt) và Minigames vào commands.json. 3. Nâng cấp bộ đọc Clipboard nhận diện đầy đủ kho thú (000 count, Gem tier) và Đội hình hiện tại từ định dạng copy thực tế [1], [2], [3] kèm dòng vũ khí, nút gỡ nhỏ X trên slot và nút gỡ toàn bộ team."

---

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Instant Execution for Quick Actions (Priority: P1) 🎯 MVP

As an active OwO farmer,  
I want quick action buttons ("Sell All", "Sacrifice All", "Open Lootbox", "Open Weapon Crate") to dispatch their Discord commands immediately upon clicking without triggering any confirmation dialogs or pre-action checks,  
So that my routine grinding flow is rapid, smooth, and uninterrupted.

**Why this priority**: Pre-action checks and modal overlay popups disrupt high-frequency gameplay. Removing them immediately delivers the streamlined experience requested by the user.

**Independent Test**: Click any of "Sell All", "Sacrifice All", "Open Lootbox", or "Open Weapon Crate" on the Quick Commands tab; verify the command is sent directly to Discord and starts cooldown without showing any confirmation overlay.

**Acceptance Scenarios**:
1. **Given** the user is on the Quick Commands tab, **When** clicking "Sell All" (`owosell all`), **Then** the application dispatches `owosell all` straight to Discord, triggers cooldown, and displays no confirmation overlay.
2. **Given** the user is on the Quick Commands tab, **When** clicking "Sacrifice All" (`owosac all`), **Then** the application dispatches `owosac all` straight to Discord without pre-checking `owozoo`.
3. **Given** the user is on the Quick Commands tab, **When** clicking "Open Lootbox" (`owolb all`) or "Open Weapon Crate" (`owowc all`), **Then** the commands are dispatched immediately with no pre-check of `owoinv`.

---

### User Story 2 - Realistic Active Battle Team Sync & Full Zoo Support (Priority: P1)

As an OwO battler,  
I want the clipboard synchronizer to accurately parse Discord team outputs formatted with multi-line slots `[1]`, `[2]`, `[3]` (including animal names on header lines and 6-character weapon IDs on the following stat lines) and capture all unlocked zoo pets (including count 0 and Gem-tier emotes),  
So that my desktop battle team and pet selections always accurately mirror my Discord account.

**Why this priority**: When users copy active teams from Discord, the actual format produced by bot OwO is multi-line with slot indicators like `[1]` and weapon stats below the pet name. Accurate parsing is required to make team management functional in real usage.

**Independent Test**: Copy a real Discord `owot` snippet containing `[1]`, `[2]`, `[3]` with weapon IDs on the line below; click "Đồng bộ Clipboard"; verify all 3 slot cards on the Team Manager tab are populated with matching pets and weapons.

**Acceptance Scenarios**:
1. **Given** a copied Discord `owot` text featuring lines starting with `[1]`, `[2]`, `[3]` followed by animal names and subsequent lines containing 6-character alphanumeric weapon IDs (e.g. `G7UM0G`), **When** clicking "Đồng bộ Clipboard", **Then** the application parses and populates the 3 animal names and weapon IDs into Slot 1, Slot 2, and Slot 3 on the Team Manager tab.
2. **Given** a copied `owozoo` text containing pets with zero counts (e.g., `unicorn: 000`, `snowman2: 000`) and Gem-tier animated emotes (`<a:gem:...>`, `<a:gcamel:...>⁰⁰¹`), **When** clicking "Đồng bộ Clipboard", **Then** all unlocked species are saved into the inventory and made available in pet dropdowns, while locked slots (`question`) are ignored.
3. **Given** pets in the inventory with varying tiers, **When** viewing any animal dropdown, **Then** pets are ordered by tier priority: `Gem > Fabled > Legendary > Mythic > Epic > Rare > Uncommon > Common`.

---

### User Story 3 - Dedicated Huntbot (Autohunt) Command Group (Priority: P2)

As an automated hunting manager,  
I want a dedicated "Huntbot (Autohunt)" command group on the Quick Commands tab with standard actions for checking, claiming, launching, and upgrading the huntbot,  
So that I can control my autohunt activities with one-click buttons.

**Why this priority**: Huntbot is a core mechanic in OwO. Having dedicated buttons with appropriate cooldowns eliminates repetitive manual typing.

**Independent Test**: Open the Quick Commands tab; verify the "Huntbot (Autohunt)" group is rendered with 6 distinct buttons, and clicking each triggers its command and cooldown correctly.

**Acceptance Scenarios**:
1. **Given** the Quick Commands tab, **When** viewing command groups, **Then** "Huntbot (Autohunt)" contains:
   - "Check Huntbot": `owohb` (Cooldown: 5s)
   - "Claim Huntbot": `owohb claim` (Cooldown: 5s)
   - "Start Huntbot (1000)": `owohb 1000` (Cooldown: 10s)
   - "Up Efficiency": `owohb upgrade eff 100` (Cooldown: 3s)
   - "Up Duration": `owohb upgrade dur 100` (Cooldown: 3s)
   - "Up Gain": `owohb upgrade gain 100` (Cooldown: 3s)
2. **Given** the Huntbot buttons, **When** any button is clicked, **Then** its command is sent to Discord and its cooldown timer counts down visually on the button.

---

### User Story 4 - Dedicated Minigames Command Group (Priority: P2)

As a casual gambler in OwO,  
I want a dedicated "Minigames" command group with 7 standard mini-games configured with 100 cowoncy bets,  
So that I can quickly play games directly from the desktop stream deck.

**Why this priority**: Mini-games are popular daily activities. Grouping them neatly keeps the interface organized and accessible.

**Independent Test**: Open the Quick Commands tab; verify the "Minigames" group contains 7 buttons with 15-second cooldowns, and each dispatches its respective 100-bet command to Discord.

**Acceptance Scenarios**:
1. **Given** the Quick Commands tab, **When** viewing command groups, **Then** "Minigames" contains:
   - "Mines (100)": `owomines 100` (Cooldown: 15s)
   - "Highlow (100)": `owohl 100` (Cooldown: 15s)
   - "Đua Ốc Sên (100)": `owosr 100` (Cooldown: 15s)
   - "Coinflip (100)": `owocf 100` (Cooldown: 15s)
   - "Slots (100)": `owos 100` (Cooldown: 15s)
   - "Blackjack (100)": `owobj 100` (Cooldown: 15s)
   - "Lottery (100)": `owolottery 100` (Cooldown: 15s)
2. **Given** any minigame button, **When** clicked, **Then** the application dispatches the command to Discord and enters a 15-second cooldown state.

---

### User Story 5 - Per-Slot Quick Removal and Full Team Clear (Priority: P3)

As a team coordinator,  
I want quick removal buttons (`✕`) on each of the 3 slot cards to remove individual pets, and a smart "Gỡ Team cũ" button to clear all pets currently in the active team sequentially,  
So that I can reconfigure or empty my battle team on Discord without manual chat commands.

**Why this priority**: Streamlines roster adjustments when trying out new pet and weapon combinations.

**Independent Test**: With pets populated in Slots 1, 2, and 3, click `✕` on Slot 1 to clear only that slot. Then click "Gỡ Team cũ" to clear the remaining pets with safe delays.

**Acceptance Scenarios**:
1. **Given** Slot 1 has an assigned pet, **When** the user clicks `✕` on Slot 1, **Then** the application sends `owo team remove <pet>` to Discord, resets Slot 1 input controls, and clears Slot 1 in `ActiveTeam`.
2. **Given** active pets exist in `ActiveTeam`, **When** the user clicks "Gỡ Team cũ", **Then** the application reads the pets from `ActiveTeam` and sends `owo team remove <pet>` for each pet sequentially with safe anti-flood delays (default 5.0s).

---

### Edge Cases

- **Existing `commands.json` Migration**: Existing users who already have an older `commands.json` file in their application directory might miss the new "Huntbot" and "Minigames" groups. The application must merge missing groups into existing configurations without overwriting custom user tweaks.
- **Multi-line `owot` Formatting Variations**: Discord copy text might format weapon IDs inside backticks (`` `G7UM0G` ``), brackets (`[G7UM0G]`), or plain text (`Weapon: G7UM0G`), or a slot may have no equipped weapon. The parser must gracefully handle empty weapons and extract clean 6-character alphanumeric identifiers regardless of wrapping punctuation.
- **Empty or Partial Slots in `owot`**: If a team has only 1 or 2 pets deployed, empty slots must not crash the parser or erase unaffected slots unexpectedly.
- **Anti-flood Protection**: Sequential commands in full team clearing must respect a minimum delay (5000ms) between commands to prevent Discord bot rate-limiting.

---

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST bypass the `SyncConfirmationOverlay` and immediately send commands for "Sell All" (`owosell all`), "Sacrifice All" (`owosac all`), "Open Lootbox" (`owolb all`), and "Open Weapon Crate" (`owowc all`).
- **FR-002**: System MUST remove `preCheckCommand` from the default configuration of "Sell All", "Sacrifice All", "Open Lootbox", and "Open Weapon Crate".
- **FR-003**: System MUST provide a "Huntbot (Autohunt)" command group containing Check Huntbot (`owohb`, 5s), Claim Huntbot (`owohb claim`, 5s), Start Huntbot (`owohb 1000`, 10s), Up Efficiency (`owohb upgrade eff 100`, 3s), Up Duration (`owohb upgrade dur 100`, 3s), and Up Gain (`owohb upgrade gain 100`, 3s).
- **FR-004**: System MUST provide a "Minigames" command group containing Mines (`owomines 100`, 15s), Highlow (`owohl 100`, 15s), Đua Ốc Sên (`owosr 100`, 15s), Coinflip (`owocf 100`, 15s), Slots (`owos 100`, 15s), Blackjack (`owobj 100`, 15s), and Lottery (`owolottery 100`, 15s).
- **FR-005**: System MUST ensure default command groups ("Huntbot", "Minigames") are automatically added to existing user configuration if not already present.
- **FR-006**: System MUST parse realistic Discord team clipboard text where slots are denoted by `[1]`, `[2]`, `[3]` or `1.`, `2.`, `3.`, with animal names on the header line and weapon IDs on the following line(s).
- **FR-007**: System MUST extract 6-character alphanumeric weapon IDs (e.g., `G7UM0G`) associated with each slot and map them to the active team.
- **FR-008**: System MUST automatically populate extracted animals and weapons into Slot 1, Slot 2, and Slot 3 on the Team Manager tab upon team synchronization.
- **FR-009**: System MUST support parsing all unlocked species in `owozoo`, including zero-count pets (`000` / `0`) and Gem-tier animated emotes (`<a:gem:...>`, `<a:gcamel:...>⁰⁰¹`), while discarding locked placeholder slots (`question`).
- **FR-010**: System MUST prioritize pets in animal selection dropdowns by rarity tier (`Gem > Fabled > Legendary > Mythic > Epic > Rare > Uncommon > Common`).
- **FR-011**: System MUST provide a dedicated quick remove button (`✕`) on each slot card that dispatches `owo team remove <pet>` to Discord and clears that specific slot.
- **FR-012**: System MUST configure "Gỡ Team cũ" to read the active team and sequentially send `owo team remove <pet>` for all non-empty slots with safe anti-flood delays.

---

### Key Entities

- **CommandGroup**: A titled section on the Quick Commands tab (e.g., "Huntbot (Autohunt)", "Minigames") containing a list of `CommandItem` actions.
- **CommandItem**: A button definition with `Id`, `Label`, `CommandText`, `CooldownSeconds`, and optional `PreCheckCommand`.
- **ActiveTeamConfig**: A state structure persisting current battle slots (`Slot1`, `Slot2`, `Slot3`) and `LastUpdated` timestamp.
- **TeamSlotInfo**: Stores `AnimalName` and optional `WeaponId` for an individual active battle slot.
- **PetItem**: Represents a pet in the collection with `Name`, `Count`, `Rarity`, `RarityRank`, `BattleCount`, and `LastSeen`.

---

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Clicking any quick farming button ("Sell All", "Sac All", "Open Lootbox", "Open Weapon Crate") triggers Discord command transmission in under 100ms with zero blocking modal dialogs.
- **SC-002**: 100% of the 13 newly specified commands across "Huntbot" and "Minigames" groups are visible, operable, and enforce their respective cooldown periods.
- **SC-003**: 100% of copied team outputs from Discord conforming to the `[1]`, `[2]`, `[3]` structure successfully extract all active pet names and weapon IDs.
- **SC-004**: All unlocked pets with count `000` or `0` and Gem tier are retained and listed in dropdowns without omitting valid pets or including locked `question` slots.
- **SC-005**: Full team removal completes all removals sequentially with a 5.0-second delay between commands without triggering bot spam flags.

---

## Assumptions

- Users have Discord open and focused or reachable via standard Windows window messaging.
- For `commands.json`, if an existing file lacks the new groups, the app will merge them seamlessly upon loading without losing user-defined custom commands.
- Weapon IDs in Discord outputs are 4 to 12 alphanumeric characters (commonly 6 characters such as `G7UM0G`).
- Standard anti-flood delay between sequential batch commands is set to 5000ms (5.0 seconds).
