using System.Text.Json.Serialization;

namespace OwOStreamDeck.Models;

public class TeamConfig
{
    [JsonPropertyName("active_preset_id")]
    public string? ActivePresetId { get; set; } = "default_team";

    [JsonPropertyName("presets")]
    public List<TeamPreset> Presets { get; set; } = new();
}
