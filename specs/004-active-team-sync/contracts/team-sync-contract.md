# Contract: Zoo & Battle Team Parser Specifications

## 1. Zoo Parsing Contract (`owozoo`)

### Input Format
Sample snippet from Discord response to `owozoo`:
```text
<a:gem:123456789> <a:gcamel:987654321>⁰⁰¹ :question:⁰⁰⁰ :question:⁰⁰⁰
<:fabled:123456789> :unicorn:⁰⁰⁰ :snowman2:⁰⁰¹
<:common:123456789> cow x12 dog: 5
```

### Extraction Grammar & Matching Rules
1. **Line Rarity Pattern**:
   ```regex
   ^<a?:(?<rarity>[a-z]+):\d+>
   ```
   Extracted rarity (e.g. `gem`, `fabled`, `common`) attaches to all pets on the line.

2. **Per-Pet Token Pattern**:
   ```regex
   (?::(?<name>[a-zA-Z0-9_\-]+):|<a?:(?<name>[a-zA-Z0-9_\-]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)
   ```
   - Matches both native emoji names `:unicorn:` and custom/animated emotes `<:name:id>`, `<a:name:id>`.
   - `count` matches superscript characters or standard integer digits.
   - If `count == 0` or `000`, pet is still recorded.
   - If `name == "question"` or `"?"`, the token is rejected.

---

## 2. Battle Team Parsing Contract (`owot` / `owo team`)

### Input Format
Sample snippet from Discord response to `owot` or `owo team`:
```text
🛡️ <@769557228189253683>'s Team
1. <:common:416520056269176842> **tiger2**
2. <:rare:416520056269176842> **whale** <:msythe:618001308426960896> `G7UM0G`
3. <:uncommon:416520056269176842> **cow**
```

### Extraction Grammar & Matching Rules
1. **Detection Header**:
   Text contains `'s team` or `'s Team` or line starting with `1.`.
2. **Slot Member Pattern**:
   ```regex
   (?<slot>[1-3])\.\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*\*\*(?<name>[^*]+)\*\*(?:\s+.*?(?:`(?<weapon>[A-Z0-9]{4,12})`|\[(?<weapon>[A-Z0-9]{4,12})\]))?
   ```
   - `slot`: `1` -> Slot 1 (Tanker), `2` -> Slot 2 (Damage), `3` -> Slot 3 (Support).
   - `name`: Animal name inside `**...**`.
   - `weapon`: Optional weapon ID inside backticks `` `...` `` or brackets `[...]`.

---

## 3. UI Event & Contract (`TeamManagerControl`)

### Event: `ActiveTeamSynced`
Raised by `InventoryService` whenever a valid `owot` text is parsed.
```csharp
public event Action<ActiveTeamConfig>? ActiveTeamSynced;
```
When invoked:
1. Slot 1 ComboBox (`_cmbAnimal1`) sets text to `Slot1.AnimalName`. Weapon ComboBox (`_cmbWeapon1`) selects `Slot1.WeaponId`.
2. Slot 2 ComboBox (`_cmbAnimal2`) sets text to `Slot2.AnimalName`. Weapon ComboBox (`_cmbWeapon2`) selects `Slot2.WeaponId`.
3. Slot 3 ComboBox (`_cmbAnimal3`) sets text to `Slot3.AnimalName`. Weapon ComboBox (`_cmbWeapon3`) selects `Slot3.WeaponId`.
