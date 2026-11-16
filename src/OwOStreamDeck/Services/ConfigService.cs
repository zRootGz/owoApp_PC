using System.IO;
using System.Text.Json;
using OwOStreamDeck.Models;

namespace OwOStreamDeck.Services;

public class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    public static CommandConfig LoadConfig(string? configPath = null)
    {
        string path = configPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "commands.json");

        try
        {
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<CommandConfig>(json, JsonOptions);
                if (config != null && config.Groups.Count > 0)
                {
                    // Sort groups by display_order
                    config.Groups = config.Groups.OrderBy(g => g.DisplayOrder).ToList();
                    return config;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load config from {path}: {ex.Message}");
        }

        // Fallback: generate and save default configuration
        var defaultConfig = CreateDefaultConfig();
        try
        {
            string json = JsonSerializer.Serialize(defaultConfig, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to write default config: {ex.Message}");
        }

        return defaultConfig;
    }

    public static CommandConfig CreateDefaultConfig()
    {
        return new CommandConfig
        {
            AppTitle = "OwO Stream Deck",
            DiscordProcessName = "Discord",
            Groups = new List<CommandGroup>
            {
                new CommandGroup
                {
                    Id = "farm",
                    Title = "🌾 Nhóm Farm chính",
                    DisplayOrder = 1,
                    Commands = new List<CommandItem>
                    {
                        new() { Id = "hunt", Label = "Hunt", CommandText = "owoh", CooldownSeconds = 15, IsPrimary = true },
                        new() { Id = "battle", Label = "Battle", CommandText = "owob", CooldownSeconds = 15, IsPrimary = true },
                        new()
                        {
                            Id = "combo_hb",
                            Label = "⚡ Combo Hunt+Battle",
                            CooldownSeconds = 15,
                            IsPrimary = true,
                            Sequence = new List<SequenceStep>
                            {
                                new() { CommandText = "owoh", DelayAfterMs = 1200 },
                                new() { CommandText = "owob", DelayAfterMs = 0 }
                            }
                        },
                        new() { Id = "pray", Label = "Pray", CommandText = "owopray", CooldownSeconds = 300, IsPrimary = false },
                        new() { Id = "curse", Label = "Curse", CommandText = "owocurse", CooldownSeconds = 300, IsPrimary = false }
                    }
                },
                new CommandGroup
                {
                    Id = "management",
                    Title = "📦 Nhóm Quản lý & Kho đồ",
                    DisplayOrder = 2,
                    Commands = new List<CommandItem>
                    {
                        new() { Id = "zoo", Label = "Zoo", CommandText = "owozoo", CooldownSeconds = 10, IsPrimary = false },
                        new() { Id = "inventory", Label = "Inventory", CommandText = "owoinv", CooldownSeconds = 5, IsPrimary = false },
                        new() { Id = "cash", Label = "Cash", CommandText = "owocash", CooldownSeconds = 5, IsPrimary = false },
                        new() { Id = "quest", Label = "Quest", CommandText = "owoquest", CooldownSeconds = 5, IsPrimary = false },
                        new() { Id = "checklist", Label = "Checklist", CommandText = "owocl", CooldownSeconds = 5, IsPrimary = false },
                        new() { Id = "daily", Label = "Daily", CommandText = "owodaily", CooldownSeconds = 10, IsPrimary = false }
                    }
                },
                new CommandGroup
                {
                    Id = "utility",
                    Title = "⚡ Nhóm Tiện ích nhanh",
                    DisplayOrder = 3,
                    Commands = new List<CommandItem>
                    {
                        new() { Id = "sell_all", Label = "Sell All", CommandText = "owosell all", CooldownSeconds = 5, IsPrimary = false },
                        new() { Id = "sacrifice_all", Label = "Sacrifice All", CommandText = "owosac all", CooldownSeconds = 5, IsPrimary = false },
                        new() { Id = "open_lootbox", Label = "Open Lootbox", CommandText = "owolb all", CooldownSeconds = 5, IsPrimary = false },
                        new() { Id = "open_weapon_crate", Label = "Open Weapon Crate", CommandText = "owowc all", CooldownSeconds = 5, IsPrimary = false }
                    }
                }
            }
        };
    }
}
