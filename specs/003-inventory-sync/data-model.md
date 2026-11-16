# Data Model: Smart Inventory Management, Production OwO Parser & Stable Dropdowns

**Branch**: `003-inventory-sync` | **Date**: 2026-11-16

---

## 1. Persistent Models (`inventory.json`)

### `InventoryData`
Root container stored in `inventory.json`.

| Field | Type | Required | Description |
|---|---|---|---|
| `last_sync` | `DateTime?` | No | Timestamp of the most recent clipboard synchronization |
| `pets` | `List<PetItem>` | Yes | Collection of owned pets and cumulative battle counts |
| `weapons` | `List<WeaponItem>` | Yes | Multi-page armory collection keyed by weapon ID |
| `items` | `List<InventoryItem>` | Yes | Collection of consumable items, lootboxes, and crates |

---

### `WeaponItem`
Represents an individual weapon in the player's armory.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | `string` | Yes | Unique alphanumeric weapon ID (e.g. "G7UM0G", "G59KWY") |
| `name` | `string` | Yes | Weapon display name (e.g. "Culling Scythe", "Bow") |
| `rarity` | `string?` | No | Weapon rarity tier (e.g. "mythic", "epic", "rare", "uncommon", "common") |
| `quality` | `string?` | No | Weapon quality percentage string (e.g. "89.5%", "68.6%") |
| `last_seen` | `DateTime?` | No | Timestamp when this weapon was last synchronized |

#### Computed Properties
```csharp
[JsonIgnore]
public string DisplayText
{
    get
    {
        if (!string.IsNullOrWhiteSpace(Rarity) && !string.IsNullOrWhiteSpace(Quality))
        {
            return $"[{Rarity.ToUpperInvariant()}] {Name} ({Quality}) - {Id}";
        }
        return string.IsNullOrWhiteSpace(Name) ? $"#{Id}" : $"#{Id} - {Name}";
    }
}

[JsonIgnore]
public int RarityRank => (Rarity?.ToLowerInvariant()) switch
{
    "fabled" => 7,
    "legendary" => 6,
    "mythic" => 5,
    "epic" => 4,
    "rare" => 3,
    "uncommon" => 2,
    "common" => 1,
    _ => 0
};

[JsonIgnore]
public double QualityValue => double.TryParse(Quality?.TrimEnd('%'), out double val) ? val : 0;
```

---

### `PetItem`
Represents an individual animal type in the player's zoo.

| Field | Type | Required | Description |
|---|---|---|---|
| `name` | `string` | Yes | Animal name/identifier (e.g. "cow", "wolf", "cat") |
| `count` | `int` | Yes | Current quantity owned in zoo |
| `battle_count` | `int` | Yes | Cumulative battles fought by this pet (preserved across syncs) |
| `last_seen` | `DateTime?` | No | Timestamp when this pet count was last updated |

---

### `InventoryItem`
Represents consumable items and loot crates.

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | `string` | Yes | Item identifier (e.g. "lootbox", "weapon_crate") |
| `name` | `string` | Yes | Item display name |
| `count` | `int` | Yes | Quantity in inventory |

---

## 2. Extended Command Model (`CommandItem`)

```csharp
[JsonPropertyName("preCheckCommand")]
public string? PreCheckCommand { get; set; }
```

---

## 3. Runtime Enumerations

```csharp
public enum SyncActionResult
{
    UpdateAndExecute, // Parse clipboard -> upsert inventory.json -> execute original command
    SkipAndExecute,   // Execute original command directly without parsing clipboard
    Cancel            // Abort original command completely
}
```

---

## 4. Multi-Page Armory Upsert Workflow

```mermaid
flowchart TD
    Start[User copies Discord owow page] --> ClickSync[Click 'Đồng bộ thủ công' or 'Đã Copy']
    ClickSync --> Regex[Parse regex with named groups: id, rarity, name, quality]
    Regex --> Loop[For each weapon match]
    Loop --> CheckExist{Exists in inventory.json?}
    CheckExist -- Yes --> Update[Update Rarity, Name, Quality, LastSeen]
    CheckExist -- No --> Append[Append new WeaponItem]
    Update --> Next[Next match]
    Append --> Next
    Next --> Save[Save inventory.json]
    Save --> Sort[Sort by RarityRank desc, QualityValue desc]
    Sort --> RefreshUI[Refresh ComboBoxes with formatted items]
```
