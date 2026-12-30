using System.Text.Json.Serialization;

namespace OwOStreamDeck.Models;

public class AppSettings
{
    [JsonPropertyName("clipboard_monitor_enabled")]
    public bool ClipboardMonitorEnabled { get; set; } = false;
}
