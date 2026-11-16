# Research: Team Manager Feature (002-team-manager)

This document details the architectural decisions, Win32 focus handling, and state management strategies for integrating the Team Manager feature into the OwO Stream Deck application.

---

## 1. Focus Management for Input Controls in a `WS_EX_NOACTIVATE` Window

### Problem
`MainForm` uses the extended window style `WS_EX_NOACTIVATE = 0x08000000` to prevent mouse clicks on command buttons from stealing focus from Discord. However, this style also prevents Windows from transferring keyboard focus to `TextBox` or `ComboBox` controls when the user clicks them, making text entry impossible by default.

### Decision
Implement explicit, on-demand activation for editable controls:
1. Attach handlers to `MouseDown` and `GotFocus` events on all `TextBox` and `ComboBox` controls within `TeamManagerControl`.
2. When triggered, invoke `DiscordService.SetForegroundWindow(form.Handle)` and invoke `control.Focus()`. This allows the operating system to deliver keyboard input directly to the clicked input box.
3. When the user clicks "Trang bị toàn bộ Team" (Deploy Team) or any quick-inspection button, `DiscordService.EnsureDiscordFocused(discordHwnd)` is called *before* pasting and submitting commands, immediately handing focus back to Discord.

### Rationale
- Completely preserves the non-activating button behavior for the primary Stream Deck tab.
- Enables standard keyboard input and editing on the Team Manager tab when the user intentionally clicks a text box.
- Seamlessly transfers focus back to Discord when commands are fired, ensuring 100% reliable clipboard injection and chat continuation.

### Alternatives Considered
- *Dynamic toggling of `WS_EX_NOACTIVATE` via `SetWindowLongPtr`*: Causes visible window flickering and requires re-creating window handles.
- *Modal Dialog / Separate Window*: Violates the compact single-overlay requirement and adds unnecessary multi-window clutter.

---

## 2. Tab Navigation & State Preservation Architecture (FR-001, FR-002)

### Decision
Avoid the legacy WinForms `TabControl` (which renders native gray borders and resists full custom dark mode theming without buggy owner-drawing). Instead, implement:
1. A custom `TabBarPanel` located between the Header bar and Body containing two styled toggle buttons:
   - `🎮 Lệnh Nhanh` (Active / Inactive states)
   - `👥 Quản lý Team` (Active / Inactive states)
2. Two container panels / user controls hosted in the main client area:
   - `_streamDeckPanel` (existing 3 groups of command buttons)
   - `_teamManagerPanel` (new 3-slot builder, presets, and quick inspection buttons)
3. Switching tabs simply toggles `Visible = true/false` and invokes `BringToFront()`.

### Rationale
- Toggling visibility preserves all running timers, cooldown countdowns, and typed text in memory with zero state loss.
- Custom button tab bar allows pixel-perfect Discord Dark Mode styling (`#1E1F22` background, Blurple underline or active background `#5865F2`).
- Ultra-fast switching (< 10ms) without creating or destroying controls.

### Alternatives Considered
- *OwnerDrawn TabControl*: WinForms `TabControl` often exhibits visual artifacts around tab headers and margins on high-DPI displays.
- *Rebuilding layout on each tab click*: Destroys active cooldown states and causes unnecessary garbage collection.

---

## 3. Asynchronous 1.5s Deploy Team Sequence (FR-005 -> FR-009)

### Decision
Implement an asynchronous deployment sequence in a dedicated `TeamService`:
1. Parse and sanitize inputs from the 3 slot cards:
   - Animal Name: Trim leading/trailing whitespace, remove newline/control characters.
   - Weapon ID: Strip leading `#`, spaces, and non-alphanumeric characters.
2. Build an ordered command queue:
   - For each slot with a valid Animal Name:
     - Step A: `owot add <animal_name>`
     - Step B (if Weapon ID is not empty): `owo equip <weapon_id> <animal_name>`
3. Execute the queue sequentially using `async/await`:
   - Send command via `InputService.SendCommandToDiscord`.
   - If not the last command, `await Task.Delay(1500, cancellationToken)`.
4. Visual feedback & lock:
   - Disable the "Deploy Team" button during execution.
   - Update button text with live step progress: e.g. `Đang trang bị (1/4)...`.
   - Integrate cancellation with the header's "Reset All" button to allow emergency aborting.

### Rationale
- 1.5-second interval eliminates OwO bot flood detection warnings.
- Step counter provides clear visual progress for the user.
- Atomic lock prevents accidental spamming or duplicate submissions.

---

## 4. Preset Storage & Schema (`teams.json`) (FR-010 -> FR-013)

### Decision
Store presets in `teams.json` in the application base directory:
- Format: JSON object containing a list of `TeamPreset` objects and an `active_preset_id`.
- Each preset contains an `id` (string), `name` (string), and `slots` (list of 3 items: `slot_number`, `role`, `animal_name`, `weapon_id`).
- If `teams.json` is missing, `TeamService` generates a default file with a sample "Team Mặc Định" preset.

### Rationale
- Human-readable and editable by users outside the app.
- Extensible for future attributes (e.g. pet level, weapon rarity).
- Compatible with `System.Text.Json` for zero-overhead deserialization.
