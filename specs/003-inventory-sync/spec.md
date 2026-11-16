# Feature Specification: Smart Inventory Management, Clean OwO Parser & UI Polish

**Feature Branch**: `003-inventory-sync`

**Created**: 2026-11-16

**Status**: Ready for Implementation

**Input**: User description: "Sửa các lỗi hiển thị giao diện trên Tab Quản lý Team (TeamManagerControl) và dọn sạch dữ liệu rác trong bộ đọc Clipboard (InventoryService)..."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Full-Width Dropdown Lists (`DropDownWidth`) in Team Manager (Priority: P1) 🎯 MVP

As a player selecting weapons and pets, when I click any ComboBox on the Team Manager tab, I want the drop-down menu to expand to full readable width (e.g., 300px - 320px) rather than being constrained to the narrow input box width (100px), so that weapon names, tiers, and IDs like `[MYTHIC] Culling Scythe (89.5%) - G7UM0G` are fully visible without truncation (`[EPIC] Cond...`).

**Why this priority**: Truncated weapon names obscure critical stats and weapon identity, forcing users to guess which item they are equipping.

**Independent Test**: Load weapons into inventory. Open Team Manager tab. Click the Slot 1 Weapon dropdown. Verify the dropped-down list opens wide (≥ 300px), cleanly showing `[MYTHIC] Culling Scythe (89.5%) - G7UM0G` and all other options in full text without any trailing ellipses or cutoffs.

**Acceptance Scenarios**:

1. **Given** weapon items formatted as `[RARITY] Name (Quality%) - ID`, **When** the user clicks any weapon ComboBox (`_cmbWeapon1..3`), **Then** the dropdown list expands with `DropDownWidth >= 300` allowing the entire formatted string to display legibly.
2. **Given** animal items in `_cmbAnimal1..3` and preset names in `_cmbPresets`, **When** dropped down, **Then** the popup width accommodates long names without clipping.
3. **Given** the ComboBox is closed, **When** rendered in the slot card, **Then** the control preserves its compact layout fitting comfortably alongside the role labels.

---

### User Story 2 - Strict OwO Regex Parser & Data Sanitization (Priority: P1)

As a player synchronizing my armory, I want the clipboard parser to strictly recognize authentic OwO bot weapon lines (backticks enclosing uppercase alphanumeric IDs with rarity emotes and bold names) and animal zoo lines, while completely rejecting and purging invalid scrap entries (such as `#05 - 6`, `#07 - 6`, or date stamps), so that my armory contains only genuine weapons and clean data.

**Why this priority**: Legacy fallback regex matching hash symbols (`#`) incorrectly grabbed message timestamps, numbers, and scrap text. Strict validation ensures clean data and reliable team equipping.

**Independent Test**: Copy a sample Discord text containing both valid weapons (`` `G7UM0G` <:mythic:123> **Culling Scythe** 89.5% ``) and scrap/dates (`#05 - 6`, `2026-11-16`). Click "Đồng bộ Clipboard". Verify only valid weapons are saved in `inventory.json`. In existing inventory, verify any legacy entries starting with `#` or lacking valid 5-10 character alphanumeric IDs are automatically filtered out when loading.

**Acceptance Scenarios**:

1. **Given** clipboard text containing OwO weapon lines, **When** parsed, **Then** the parser strictly matches `` `(?<id>[A-Z0-9]{5,10})`\s+<:(?<rarity>[a-z]+):\d+>(?:<:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*\s+(?<quality>[\d.]+%) ``.
2. **Given** scrap text such as `#05 - 6`, `#07 - 6`, or date strings, **When** parsed, **Then** these lines are completely ignored and never added as weapons.
3. **Given** existing `inventory.json` contains legacy or corrupt entries with invalid IDs (e.g. `05`, `07`, or starting with `#`), **When** `GetWeapons()` is called, **Then** the system filters them out and retains only valid OwO weapons.

---

### User Story 3 - Pixel-Perfect Layout Without Text Truncation (Priority: P1)

As a player viewing the Team Manager tab, I want all labels ("Đội hình:", "Tên thú:", "Vũ khí:") and action buttons ("🚀 Trang bị toàn bộ Team", "📥 Đồng bộ Clipboard", "🗑️ Xóa Kho") to display their full text cleanly without any clipped or truncated characters.

**Why this priority**: Clipped text impairs readability and makes the interface look unpolished.

**Independent Test**: Open Team Manager tab. Inspect all labels: "Đội hình:", "Tên thú:", "Vũ khí:", and all button texts. Verify every character has adequate padding and no text wraps or clips against control boundaries.

**Acceptance Scenarios**:

1. **Given** the Preset selection row, **When** rendered, **Then** the label "Đội hình:" displays fully without clipping.
2. **Given** each 3-slot card, **When** rendered, **Then** the labels "Tên thú:" and "Vũ khí:" have sufficient width (>= 60px) and display their trailing colons clearly.
3. **Given** the Deploy Team button, **When** rendered, **Then** "🚀 Trang bị toàn bộ Team" displays with proper horizontal margins and no text overflow.

---

### User Story 4 - Multi-Page Armory Upsert & Clear Inventory (Priority: P2)

As a player with multiple weapon pages, I want to sync page after page (`owow`, `owow 2`) into `inventory.json` with upsert by weapon ID without overwriting previous pages, and have a "🗑️ Xóa Kho" button to reset data when needed.

**Why this priority**: Players accumulate weapons across multiple inventory pages.

**Acceptance Scenarios**:

1. **Given** page 1 weapons already saved, **When** page 2 is synced, **Then** page 2 weapons are added while page 1 weapons remain.
2. **Given** "🗑️ Xóa Kho" is clicked, **When** confirmed by the user, **Then** armory data is reset and dropdowns refresh to empty.

---

### User Story 5 - Precision Team Battle Deployment Command Generation (Priority: P2)

As a player deploying my battle team, when I click "🚀 Trang bị toàn bộ Team", I want the application to send `owo team add <tên_thú>` (the official OwO battle team command) followed by `owo equip <mã_vũ_khí> <tên_thú>` into Discord.

**Why this priority**: OwO bot requires `owo team add` to populate the 3-pet battle team.

**Acceptance Scenarios**:

1. **Given** Slot 1 has animal `cow` and weapon `[MYTHIC] Culling Scythe (89.5%) - G7UM0G`, **When** deployed, **Then** Discord receives `owo team add cow` and subsequently `owo equip G7UM0G cow`.

---

### Edge Cases

- **Long Weapon Names**: Weapons with names over 30 characters (e.g. `Fine Wounding Dual Crossbow`) fit comfortably within the 320px `DropDownWidth`.
- **Legacy Corrupted IDs in `inventory.json`**: An automated sanitation pass runs upon loading `inventory.json` to purge entries whose ID does not match `^[A-Z0-9]{5,10}$`.
- **Empty Weapon Selection**: If a team slot has no weapon selected, only `owo team add <animal>` is sent without `owo equip`.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: All ComboBox controls for weapons (`_cmbWeapon1..3`), animals (`_cmbAnimal1..3`), and presets (`_cmbPresets`) MUST have their `DropDownWidth` set to at least 300px (or dynamically computed) so no item text is truncated in the popup list.
- **FR-002**: All label controls on `TeamManagerControl` MUST have sufficient width: "Đội hình:" (>= 65px), "Tên thú:" (>= 58px), "Vũ khí:" (>= 52px).
- **FR-003**: The Clipboard Parser MUST strictly use the official OwO weapon regex:
  `(?<id>[A-Z0-9]{5,10})\s+<:(?<rarity>[a-z]+):\d+>(?:<:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*\s+(?<quality>[\d.]+%)`
- **FR-004**: The parser MUST NOT match any lines starting with `#` or containing arbitrary non-OwO numbers.
- **FR-005**: `InventoryService` MUST sanitize `Weapons` on load and when retrieving, filtering out any entry whose `Id` does not conform to valid alphanumeric OwO weapon codes (`^[A-Z0-9]{5,10}$`).
- **FR-006**: Team deployment MUST transmit strictly `owo team add <animal>` followed by `owo equip <weaponId> <animal>`.
- **FR-007**: `TeamManagerControl` MUST include a "🗑️ Xóa Kho" button with confirmation prompt to reset armory data.
- **FR-008**: The application MUST preserve `TopMost = true` at all times without window sinking or auto-minimization.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of weapon items in ComboBox dropdowns display completely without text truncation ellipses (`...`).
- **SC-002**: 0% scrap or corrupt entries (like `#05 - 6`) appear in the weapon dropdown after sync or loading.
- **SC-003**: All UI labels on the Team Manager tab display with 100% visible characters without clipping.
- **SC-004**: Deployment dispatches valid `owo team add <animal>` commands to Discord.
