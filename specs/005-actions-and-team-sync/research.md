# Research: Quick Actions Optimization, Command Expansions, and Realistic Team Sync

## Phase 0: Technical Research & Architecture Decisions

### 1. PreCheckCommand Removal & StreamDeckControl AutoScroll

#### Context & Problem
In the previous implementation, high-frequency farming buttons ("Sell All", "Sacrifice All", "Open Lootbox", "Open Weapon Crate") had `PreCheckCommand` configured, causing `SyncConfirmationOverlay` to appear and block the user until confirmation. Additionally, adding 13 new buttons (2 new groups) increases the height of the Quick Commands view beyond typical window bounds.

#### Decisions
- **PreCheckCommand Removal**: Set `PreCheckCommand = null` in the default command definitions for `sell_all`, `sac_all`, `open_lootbox`, and `open_crate` in `ConfigService.cs` and `commands.json`.
- **Immediate Dispatch**: In `StreamDeckControl.OnCommandButtonClick`, when `PreCheckCommand` is null or empty, bypass `_showSyncConfirmation` completely and immediately invoke `_cooldownManager.TriggerCommandAsync` to dispatch the command to Discord via `InputService.SendCommandToDiscord`.
- **AutoScroll Support**: In `StreamDeckControl.cs`, configure:
  ```csharp
  AutoScroll = true;
  Dock = DockStyle.Fill;
  ```
  And ensure the inner `FlowLayoutPanel` or layout container expands vertically with `AutoSize = true` and `AutoSizeMode = AutoSizeMode.GrowAndShrink` so the user can smoothly scroll vertically with the mouse wheel or scrollbar.

---

### 2. Backward-Compatible `commands.json` Migration

#### Context & Problem
Users with an existing `commands.json` from earlier versions will not have the new "Huntbot (Autohunt)" or "Minigames" groups. Simply overwriting `commands.json` would erase custom hotkeys, commands, or cooldowns the user modified.

#### Decision
In `ConfigService.LoadConfig()`, implement a non-destructive group merge:
1. Check if a group with `Id == "huntbot"` or `Title == "Huntbot (Autohunt)"` exists in `config.Groups`. If missing, add the default Huntbot group.
2. Check if a group with `Id == "minigames"` or `Title == "Minigames"` exists in `config.Groups`. If missing, add the default Minigames group.
3. For existing groups, ensure `PreCheckCommand` is cleared for `sell_all`, `sac_all`, `open_lootbox`, `open_crate`.
4. If modifications were made during merge, save the updated config back to `commands.json`.

---

### 3. Realistic Multi-line `owot` Parsing Architecture

#### Context & Problem
When copying the battle team embed from OwO on Discord, the actual output is multi-line with slot indicators formatted as `[1]`, `[2]`, `[3]` followed by the animal name on that line, and the pet's stats (Level, HP, DMG, DEF, Weapon ID, Quality) on the next line:
```text
[1]  snowman
Lvl 18 (49%) • HP 1200 • DMG 350 • DEF 150 • Weapon 39%G59KWX    54.2%
[2]  tiger2
Lvl 45 (12%) • HP 2000 • DMG 500 • DEF 250 • Weapon 10%A1B2C3    82.1%
[3]  cow
Lvl 30 (90%) • HP 2500 • DMG 150 • DEF 300
```
Sometimes single-line formats (`1. <:rare:123> **tiger2** `G7UM0G``) are also encountered.

#### Decision
In `InventoryService.TryParseTeamOutput`:
1. **Primary Multi-line Matcher**:
   Use `RegexOptions.Multiline | RegexOptions.IgnoreCase`:
   ```regex
   \[(?<slot>[1-3])\]\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*(?<pet>[a-zA-Z0-9_\-]+)\r?\n(?:Lvl\s+\d+|[^\r\n]*?)(?:(?<weaponId>[A-Z0-9]{6})\s+[\d.]+%)?
   ```
   Or a flexible two-stage block parser:
   - Identify slot headers matching `(?:^|\r?\n)\s*\[(?<slot>[1-3])\]\s*(?:<[^>]+>\s*)?(?<pet>[a-zA-Z0-9_\-]+)`.
   - For each slot block up to the next `[1-3]` header or end-of-text, extract weapon ID matching `(?<weaponId>[A-Z0-9]{6})\s+[\d.]+%'` or `` `(?<weaponId>[A-Z0-9]{4,12})` ``.
2. **Fallback Single-line Matcher**:
   Retain the single-line regex for `1. <:rarity:id> **name** weapon`.
3. Extract `pet` and `weaponId`, store into `ActiveTeamConfig.Slot1..3`, trigger `ActiveTeamSynced`, and persist to `inventory.json`.

---

### 4. Full Zoo Recognition (`000` Count & Animated Gem Emotes)

#### Context & Problem
Standard zoo output displays `count` as superscripts (`⁰⁰¹`) or numbers (`000`, `0`). In previous versions, pets with count 0 were filtered out. But in OwO Battle, any unlocked pet can be deployed regardless of count.

#### Decision
- Parse line rarity header: `^<a?:(?<rarity>[a-z]+):\d+>`
- Match tokens: `(?::(?<name>[a-zA-Z0-9_\-]+):|<a?:(?<name>[a-zA-Z0-9_\-]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)`
- Convert superscript `⁰⁰⁰` -> `0`, allow `count >= 0`.
- Explicitly reject locked placeholder: `name.Equals("question", StringComparison.OrdinalIgnoreCase) || name.Equals("?")`.
- ComboBox sorting in `GetPets()`:
  `RarityRank`: `gem` (8) > `fabled` (7) > `legendary` (6) > `mythic` (5) > `epic` (4) > `rare` (3) > `uncommon` (2) > `common` (1) > other (0), then by `Name` ascending.

---

### 5. Slot Quick Remove & Team Clear Delays

#### Context & Problem
Discord bot OwO enforces anti-flood rate limits. Sending 3 team removal commands too quickly triggers bot timeout.

#### Decision
- **Slot Quick Remove (`✕`)**:
  - Button placed at `(288, 4)` on each slot card in `TeamManagerControl.cs`.
  - When clicked: sends `owo team remove <animal>`, resets slot inputs, calls `InventoryService.Instance.ClearActiveTeamSlot(slotNumber)`.
- **Full Team Clear ("🗑️ Gỡ Team cũ")**:
  - Reads non-empty pets from `ActiveTeam` (falling back to current slot inputs).
  - Dispatches `owo team remove <animal>` with `Task.Delay(2500)` (or configured delay `2500ms`) between sequential commands.
  - Clears `ActiveTeam` via `InventoryService.Instance.SetActiveTeam(null)` upon completion and clears all 3 slot cards.
