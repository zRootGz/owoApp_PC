using System.Text.Json.Serialization;

namespace OwOStreamDeck.Models;

public class CommandGroup
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("display_order")]
    public int DisplayOrder { get; set; } = 0;

    [JsonPropertyName("commands")]
    public List<CommandItem> Commands { get; set; } = new();
}

public class CommandConfig
{
    [JsonPropertyName("app_title")]
    public string AppTitle { get; set; } = "OwO Stream Deck";

    [JsonPropertyName("discord_process_name")]
    public string DiscordProcessName { get; set; } = "Discord";

    [JsonPropertyName("groups")]
    public List<CommandGroup> Groups { get; set; } = new();
}
