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
                    bool modified = false;

                    // Ensure PreCheckCommand is cleared for all commands (US1)
                    foreach (var g in config.Groups)
                    {
                        foreach (var cmd in g.Commands)
                        {
                            if (!string.IsNullOrEmpty(cmd.PreCheckCommand))
                            {
                                cmd.PreCheckCommand = null;
                                modified = true;
                            }
                        }
                    }

                    // Non-destructive merge: Check if Huntbot group exists (US3)
                    if (!config.Groups.Any(g => g.Id.Equals("huntbot", StringComparison.OrdinalIgnoreCase) ||
                                                g.Title.Contains("Huntbot", StringComparison.OrdinalIgnoreCase)))
                    {
                        config.Groups.Add(CreateHuntbotGroup());
                        modified = true;
                    }

                    // Check if Minigames group exists (US4)
                    if (!config.Groups.Any(g => g.Id.Equals("minigames", StringComparison.OrdinalIgnoreCase) ||
                                                g.Title.Contains("Minigames", StringComparison.OrdinalIgnoreCase)))
                    {
                        config.Groups.Add(CreateMinigamesGroup());
                        modified = true;
                    }

                    config.Groups = config.Groups.OrderBy(g => g.DisplayOrder).ToList();

                    if (modified)
                    {
                        try
                        {
                            string updatedJson = JsonSerializer.Serialize(config, JsonOptions);
                            File.WriteAllText(path, updatedJson);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Failed to update commands.json during merge: {ex.Message}");
                        }
                    }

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
                },
                CreateHuntbotGroup(),
                CreateMinigamesGroup()
            }
        };
    }

    public static CommandGroup CreateHuntbotGroup()
    {
        return new CommandGroup
        {
            Id = "huntbot",
            Title = "🤖 Huntbot (Autohunt)",
            DisplayOrder = 4,
            Commands = new List<CommandItem>
            {
                new() { Id = "hb_check", Label = "Check Huntbot", CommandText = "owohb", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "hb_claim", Label = "Claim Huntbot", CommandText = "owohb claim", CooldownSeconds = 5, IsPrimary = true },
                new() { Id = "hb_start", Label = "Start Huntbot (1000)", CommandText = "owohb 1000", CooldownSeconds = 10, IsPrimary = true },
                new() { Id = "hb_up_eff", Label = "Up Efficiency", CommandText = "owohb upgrade eff 100", CooldownSeconds = 3, IsPrimary = false },
                new() { Id = "hb_up_dur", Label = "Up Duration", CommandText = "owohb upgrade dur 100", CooldownSeconds = 3, IsPrimary = false },
                new() { Id = "hb_up_gain", Label = "Up Gain", CommandText = "owohb upgrade gain 100", CooldownSeconds = 3, IsPrimary = false }
            }
        };
    }

    public static CommandGroup CreateMinigamesGroup()
    {
        return new CommandGroup
        {
            Id = "minigames",
            Title = "🎲 Minigames",
            DisplayOrder = 5,
            Commands = new List<CommandItem>
            {
                new() { Id = "mg_mines", Label = "Mines (100)", CommandText = "owomines 100", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_highlow", Label = "Highlow (100)", CommandText = "owohl 100", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_snail", Label = "Đua Ốc Sên (100)", CommandText = "owosr 100", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_coinflip", Label = "Coinflip (100)", CommandText = "owocf 100", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_slots", Label = "Slots (100)", CommandText = "owos 100", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_blackjack", Label = "Blackjack (100)", CommandText = "owobj 100", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_lottery", Label = "Lottery (100)", CommandText = "owolottery 100", CooldownSeconds = 15, IsPrimary = false }
            }
        };
    }
}
