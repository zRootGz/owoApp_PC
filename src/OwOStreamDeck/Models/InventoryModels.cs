using System.Globalization;
using System.Text.Json.Serialization;

namespace OwOStreamDeck.Models;

public enum SyncActionResult
{
    UpdateAndExecute,
    SkipAndExecute,
    Cancel
}

public class InventoryData
{
    [JsonPropertyName("last_sync")]
    public DateTime? LastSync { get; set; }

    [JsonPropertyName("active_team")]
    public ActiveTeamConfig? ActiveTeam { get; set; }

    [JsonPropertyName("pets")]
    public List<PetItem> Pets { get; set; } = new();

    [JsonPropertyName("weapons")]
    public List<WeaponItem> Weapons { get; set; } = new();

    [JsonPropertyName("items")]
    public List<InventoryItem> Items { get; set; } = new();
}

public class ActiveTeamConfig
{
    [JsonPropertyName("slot1")]
    public TeamSlotInfo? Slot1 { get; set; }

    [JsonPropertyName("slot2")]
    public TeamSlotInfo? Slot2 { get; set; }

    [JsonPropertyName("slot3")]
    public TeamSlotInfo? Slot3 { get; set; }

    [JsonPropertyName("last_updated")]
    public DateTime? LastUpdated { get; set; }
}

public class TeamSlotInfo
{
    [JsonPropertyName("animal_name")]
    public string AnimalName { get; set; } = string.Empty;

    [JsonPropertyName("weapon_id")]
    public string? WeaponId { get; set; }
}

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

    public override string ToString() => Name;
}

public class WeaponItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("rarity")]
    public string? Rarity { get; set; }

    [JsonPropertyName("quality")]
    public string? Quality { get; set; }

    [JsonPropertyName("last_seen")]
    public DateTime? LastSeen { get; set; }

    [JsonIgnore]
    public string DisplayText
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Rarity) && !string.IsNullOrWhiteSpace(Quality))
            {
                return $"[{Rarity.ToUpperInvariant()}] {Name} ({Quality}) - {Id}";
            }
            if (!string.IsNullOrWhiteSpace(Rarity))
            {
                return $"[{Rarity.ToUpperInvariant()}] {Name} - {Id}";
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
    public double QualityValue
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Quality)) return 0;
            string num = Quality.Trim().TrimEnd('%');
            return double.TryParse(num, NumberStyles.Any, CultureInfo.InvariantCulture, out double val) ? val : 0;
        }
    }

    public override string ToString() => DisplayText;
}

public class InventoryItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("count")]
    public int Count { get; set; } = 0;

    public override string ToString() => $"{Name} x{Count}";
}
