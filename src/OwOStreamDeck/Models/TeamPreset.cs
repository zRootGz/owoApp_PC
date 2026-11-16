using System.Text.Json.Serialization;

namespace OwOStreamDeck.Models;

public class TeamSlot
{
    [JsonPropertyName("slot_number")]
    public int SlotNumber { get; set; } = 1;

    [JsonPropertyName("role")]
    public string Role { get; set; } = "Tanker";

    [JsonPropertyName("animal_name")]
    public string AnimalName { get; set; } = string.Empty;

    [JsonPropertyName("weapon_id")]
    public string? WeaponId { get; set; } = string.Empty;
}

public class TeamPreset
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("name")]
    public string Name { get; set; } = "Đội hình mới";

    [JsonPropertyName("slots")]
    public List<TeamSlot> Slots { get; set; } = new();

    public override string ToString() => Name;
}
