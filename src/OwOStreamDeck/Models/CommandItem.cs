using System.Text.Json.Serialization;

namespace OwOStreamDeck.Models;

public class SequenceStep
{
    [JsonPropertyName("command_text")]
    public string CommandText { get; set; } = string.Empty;

    [JsonPropertyName("delay_after_ms")]
    public int DelayAfterMs { get; set; } = 0;
}

public class CommandItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("command_text")]
    public string? CommandText { get; set; }

    [JsonPropertyName("cooldown_seconds")]
    public int CooldownSeconds { get; set; } = 5;

    [JsonPropertyName("is_primary")]
    public bool IsPrimary { get; set; } = false;

    [JsonPropertyName("sequence")]
    public List<SequenceStep>? Sequence { get; set; }

    [JsonPropertyName("preCheckCommand")]
    public string? PreCheckCommand { get; set; }

    [JsonIgnore]
    public bool IsSequence => Sequence != null && Sequence.Count > 0;

    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Label))
            return false;

        if (CooldownSeconds < 0)
            return false;

        if (!IsSequence && string.IsNullOrWhiteSpace(CommandText))
            return false;

        return true;
    }
}
