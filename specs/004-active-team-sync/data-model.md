# Data Model: Full Zoo Recognition & Active Battle Team Sync

## Overview
This document specifies the updated data structures for `inventory.json` and in-memory models in `src/OwOStreamDeck/Models/` to support full zoo tracking (with zero-count and gem tiers) and active battle team synchronization.

---

## 1. Entity Definitions

### PetItem (Updated)
Represents an animal species in the player's collection.

| Field | Type | JSON Key | Required | Description |
|-------|------|----------|----------|-------------|
| `Name` | `string` | `"name"` | Yes | Unique lowercase name of the animal (e.g. `cow`, `unicorn`, `gcamel`). |
| `Count` | `int` | `"count"` | Yes | Number of owned pets (>= 0). Allowed to be `0` for unlocked species. |
| `Rarity` | `string?` | `"rarity"` | No | Rarity tier derived from header emote (e.g. `gem`, `mythic`, `common`). |
| `BattleCount` | `int` | `"battle_count"` | Yes | Number of battles participated in (preserved across syncs). |
| `LastSeen` | `DateTime?` | `"last_seen"` | No | Timestamp of the last time this pet was seen in sync. |

**Rarity Ranking Logic**:
```csharp
public int RarityRank => (Rarity?.ToLowerInvariant()) switch
{
    "gem" => 8,
    "fabled" => 7,
    "legendary" => 6,
    "mythic" => 5,
    "epic" => 4,
    "rare" => 3,
    "uncommon" => 2,
    "common" => 1,
    _ => 0
};
```

---

### TeamSlotInfo (New)
Represents the active member of a single slot in the battle team.

| Field | Type | JSON Key | Required | Description |
|-------|------|----------|----------|-------------|
| `AnimalName` | `string` | `"animal_name"` | Yes | Name of the animal in this slot. |
| `WeaponId` | `string?` | `"weapon_id"` | No | 4-12 character uppercase alphanumeric weapon ID if equipped. |

---

### ActiveTeamConfig (New)
Represents the synchronized live battle team from Discord (`owot`).

| Field | Type | JSON Key | Required | Description |
|-------|------|----------|----------|-------------|
| `Slot1` | `TeamSlotInfo?` | `"slot1"` | No | Tanker slot pet and weapon. |
| `Slot2` | `TeamSlotInfo?` | `"slot2"` | No | Damage slot pet and weapon. |
| `Slot3` | `TeamSlotInfo?` | `"slot3"` | No | Support slot pet and weapon. |
| `LastUpdated` | `DateTime?` | `"last_updated"` | No | Timestamp of the last team synchronization. |

---

### InventoryData (Updated Root)
Root schema stored in `inventory.json`.

| Field | Type | JSON Key | Required | Description |
|-------|------|----------|----------|-------------|
| `LastSync` | `DateTime?` | `"last_sync"` | No | Timestamp of last general sync. |
| `Pets` | `List<PetItem>` | `"pets"` | Yes | List of all unlocked animal species. |
| `Weapons` | `List<WeaponItem>` | `"weapons"` | Yes | List of synchronized weapons. |
| `Items` | `List<InventoryItem>` | `"items"` | Yes | List of inventory items (crates, lootboxes). |
| `ActiveTeam` | `ActiveTeamConfig?` | `"active_team"` | No | Current synchronized battle team. |

---

## 2. JSON Storage Format (`inventory.json`)

```json
{
  "last_sync": "2026-11-17T15:00:00Z",
  "active_team": {
    "slot1": {
      "animal_name": "tiger2",
      "weapon_id": null
    },
    "slot2": {
      "animal_name": "whale",
      "weapon_id": "G7UM0G"
    },
    "slot3": {
      "animal_name": "cow",
      "weapon_id": null
    },
    "last_updated": "2026-11-17T15:00:00Z"
  },
  "pets": [
    {
      "name": "gcamel",
      "count": 1,
      "rarity": "gem",
      "battle_count": 0,
      "last_seen": "2026-11-17T15:00:00Z"
    },
    {
      "name": "unicorn",
      "count": 0,
      "rarity": "fabled",
      "battle_count": 5,
      "last_seen": "2026-11-17T15:00:00Z"
    },
    {
      "name": "cow",
      "count": 12,
      "rarity": "common",
      "battle_count": 24,
      "last_seen": "2026-11-17T15:00:00Z"
    }
  ],
  "weapons": [
    {
      "id": "G7UM0G",
      "name": "Culling Scythe",
      "rarity": "mythic",
      "quality": "89.5%",
      "last_seen": "2026-11-17T15:00:00Z"
    }
  ],
  "items": [
    {
      "id": "lootbox",
      "name": "Lootbox",
      "count": 0
    }
  ]
}
```
