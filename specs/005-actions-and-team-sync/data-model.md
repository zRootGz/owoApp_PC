# Data Model: Quick Actions Optimization, Command Expansions, and Realistic Team Sync

## Entities & Schemas

### 1. `CommandConfig` & `CommandGroup`

Persisted in `commands.json`.

```json
{
  "discordProcessName": "Discord",
  "groups": [
    {
      "id": "farming",
      "title": "Hành Động Nhanh (Farming)",
      "items": [
        {
          "id": "sell_all",
          "label": "Bán Tất Cả",
          "commandText": "owosell all",
          "cooldownSeconds": 5,
          "preCheckCommand": null
        }
      ]
    },
    {
      "id": "huntbot",
      "title": "Huntbot (Autohunt)",
      "items": [
        {
          "id": "hb_check",
          "label": "Check Huntbot",
          "commandText": "owohb",
          "cooldownSeconds": 5,
          "preCheckCommand": null
        },
        {
          "id": "hb_claim",
          "label": "Claim Huntbot",
          "commandText": "owohb claim",
          "cooldownSeconds": 5,
          "preCheckCommand": null
        },
        {
          "id": "hb_start",
          "label": "Start Huntbot (1000)",
          "commandText": "owohb 1000",
          "cooldownSeconds": 10,
          "preCheckCommand": null
        },
        {
          "id": "hb_up_eff",
          "label": "Up Efficiency",
          "commandText": "owohb upgrade eff 100",
          "cooldownSeconds": 3,
          "preCheckCommand": null
        },
        {
          "id": "hb_up_dur",
          "label": "Up Duration",
          "commandText": "owohb upgrade dur 100",
          "cooldownSeconds": 3,
          "preCheckCommand": null
        },
        {
          "id": "hb_up_gain",
          "label": "Up Gain",
          "commandText": "owohb upgrade gain 100",
          "cooldownSeconds": 3,
          "preCheckCommand": null
        }
      ]
    },
    {
      "id": "minigames",
      "title": "Minigames",
      "items": [
        {
          "id": "mg_mines",
          "label": "Mines (100)",
          "commandText": "owomines 100",
          "cooldownSeconds": 15,
          "preCheckCommand": null
        },
        {
          "id": "mg_highlow",
          "label": "Highlow (100)",
          "commandText": "owohl 100",
          "cooldownSeconds": 15,
          "preCheckCommand": null
        },
        {
          "id": "mg_snail",
          "label": "Đua Ốc Sên (100)",
          "commandText": "owosr 100",
          "cooldownSeconds": 15,
          "preCheckCommand": null
        },
        {
          "id": "mg_coinflip",
          "label": "Coinflip (100)",
          "commandText": "owocf 100",
          "cooldownSeconds": 15,
          "preCheckCommand": null
        },
        {
          "id": "mg_slots",
          "label": "Slots (100)",
          "commandText": "owos 100",
          "cooldownSeconds": 15,
          "preCheckCommand": null
        },
        {
          "id": "mg_blackjack",
          "label": "Blackjack (100)",
          "commandText": "owobj 100",
          "cooldownSeconds": 15,
          "preCheckCommand": null
        },
        {
          "id": "mg_lottery",
          "label": "Lottery (100)",
          "commandText": "owolottery 100",
          "cooldownSeconds": 15,
          "preCheckCommand": null
        }
      ]
    }
  ]
}
```

---

### 2. `ActiveTeamConfig` & `TeamSlotInfo`

Persisted in `inventory.json`.

```json
{
  "active_team": {
    "slot1": {
      "animal_name": "snowman",
      "weapon_id": "G59KWX"
    },
    "slot2": {
      "animal_name": "tiger2",
      "weapon_id": null
    },
    "slot3": {
      "animal_name": "cow",
      "weapon_id": null
    },
    "last_updated": "2026-11-17T15:40:00.000Z"
  }
}
```

---

### 3. `PetItem`

```csharp
public class PetItem
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("count")]
    public int Count { get; set; } = 0;

    [JsonPropertyName("rarity")]
    public string? Rarity { get; set; }

    [JsonPropertyName("battle_count")]
    public int BattleCount { get; set; } = 0;

    [JsonPropertyName("last_seen")]
    public DateTime? LastSeen { get; set; }

    [JsonIgnore]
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

    [JsonIgnore]
    public string DisplayText => string.IsNullOrWhiteSpace(Rarity)
        ? Name
        : $"[{Rarity.ToUpperInvariant()}] {Name}";
}
```
