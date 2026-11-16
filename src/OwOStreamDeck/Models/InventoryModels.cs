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

    [JsonPropertyName("pets")]
    public List<PetItem> Pets { get; set; } = new();

    [JsonPropertyName("weapons")]
    public List<WeaponItem> Weapons { get; set; } = new();

    [JsonPropertyName("items")]
    public List<InventoryItem> Items { get; set; } = new();
}

public class PetItem
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("count")]
    public int Count { get; set; } = 0;

    [JsonPropertyName("battle_count")]
    public int BattleCount { get; set; } = 0;

    [JsonPropertyName("last_seen")]
    public DateTime? LastSeen { get; set; }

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
