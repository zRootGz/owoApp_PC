# Technical Research: Full Zoo Recognition & Active Battle Team Sync

## Overview
This research resolves implementation unknowns for extending `InventoryService.cs` (Zoo & Team parsing) and `TeamManagerControl.cs` (Per-slot quick remove and automated team sync) in the C# WinForms (.NET 8.0) OwO Stream Deck application.

---

## 1. Zoo Parsing: Full Unlocked Pet Recognition & Animated Gem Tier

### Context & Problem
Currently, `InventoryService.ParseTextAndSync` ignores pets with `count == 0` because of an explicit check `count > 0`. Additionally, the previous regex only handled standard static emotes `<:name:id>` without supporting animated emotes `<a:name:id>` (common in Discord Nitro / custom bot emotes like `<a:gem:...>` or `<a:gcamel:...>`).

### Decision & Regex Design
1. **Rarity Line Header**:
   Parse the line start for rarity indicator:
   ```regex
   ^<a?:(?<rarity>[a-z]+):\d+>
   ```
   Ranks:
   `gem` (8) > `fabled` (7) > `legendary` (6) > `mythic` (5) > `epic` (4) > `rare` (3) > `uncommon` (2) > `common` (1) > other (0).
   Each pet parsed on that line inherits the line's detected rarity.

2. **Per-Pet Token Parsing**:
   Support both standard emoji names and animated/custom emojis:
   ```regex
   (?::(?<name>[a-zA-Z0-9_\-]+):|<a?:(?<name>[a-zA-Z0-9_\-]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)
   ```
   - Normalizes superscript `⁰⁰⁰` to integer `0`, `⁰⁰¹` to `1`, etc.
   - Accepts standard digits (`000` -> `0`, `0` -> `0`).
   - Condition changed from `count > 0` to `count >= 0`.
   - Excludes locked placeholder tokens: `name.Equals("question", StringComparison.OrdinalIgnoreCase)` or `name.Equals("?")`.

3. **Dropdown Ordering**:
   In `GetPets()`:
   ```csharp
   _cachedData.Pets
       .Where(p => !WeaponPetBlacklist.Contains(p.Name))
       .OrderByDescending(p => p.RarityRank)
       .ThenBy(p => p.Name)
       .ToList();
   ```

---

## 2. Active Battle Team Sync from `owot` / `owo team`

### Context & Discord Formatting
When players send `owot` or `owo team` on Discord, the bot responds with a message formatted as:
```text
🛡️ <@769557228189253683>'s Team
1. <:common:416520056269176842> **cow**
2. <:uncommon:416520056269176842> **wolf** `[G7UM0G]`
3. <:rare:416520056269176842> **cat**
```
Or variant:
```text
🛡️ <@769557228189253683>'s team
1. **tiger2**
2. **whale** <:msythe:618001308426960896> `G7UM0G`
3. **cow**
```

### Decision & Parser Architecture
1. **Team Message Detection**:
   Checks whether text contains `'s team` or `'s Team` or line structure matching `1.`, `2.`, `3.`.
2. **Team Member Regex**:
   ```regex
   (?<slot>[1-3])\.\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*\*\*(?<name>[^*]+)\*\*(?:\s+.*?(?:`(?<weapon>[A-Z0-9]{4,12})`|\[(?<weapon>[A-Z0-9]{4,12})\]))?
   ```
   Captures:
   - `slot`: 1, 2, or 3
   - `name`: Clean animal name
   - `weapon`: Optional 4-12 character alphanumeric weapon ID
3. **Data Model**:
   Store in `inventory.json` under `active_team`:
   ```json
   "active_team": {
     "slot1": { "animal_name": "tiger2", "weapon_id": null },
     "slot2": { "animal_name": "whale", "weapon_id": "G7UM0G" },
     "slot3": { "animal_name": "cow", "weapon_id": null },
     "last_updated": "2026-11-17T15:00:00Z"
   }
   ```
4. **Auto-Populate Trigger**:
   Raise `ActiveTeamSynced` event on `InventoryService`.
   `TeamManagerControl` subscribes and updates `_cmbAnimal1..3` and `_cmbWeapon1..3` on the UI thread without user manual typing.

---

## 3. Per-Slot Quick Remove Button & Clear Team Sequence

### Context & UX
Players want quick single-click ability to remove a pet from a single slot, and an automated full clear.

### Decision
1. **Per-Slot Quick Remove Button (`✕`)**:
   Add a small flat button to each slot card in `TeamManagerControl.cs`:
   - Location: `(292, 4)`, Size: `(22, 20)`.
   - Text: `"✕"`, Font: `Segoe UI 8.5pt Bold`.
   - Normal Color: `#949BA4` (TextMuted), Hover: `#DA373C` (Danger Red).
   - Click Handler:
     1. Verify slot has a non-empty pet name.
     2. Send `owo team remove <animal>` to Discord via `InputService.SendCommandToDiscord`.
     3. Clear ComboBoxes in that slot card.
     4. Clear corresponding slot in `ActiveTeam` and notify status bar.
2. **"🗑️ Gỡ Team cũ" (Clear Team)**:
   - Reads non-empty animals from `ActiveTeam` (or fallback to UI slot text if `ActiveTeam` is empty).
   - Generates sequential steps: `owo team remove <animal>`.
   - Executes with `Task.Delay(2500, cancellationToken)` to respect OwO anti-flood safety limits.
   - Clears `ActiveTeam` and slot inputs upon completion.
