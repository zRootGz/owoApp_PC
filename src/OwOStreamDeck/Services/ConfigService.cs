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

                            // Update hotkey labels for v1.2.0 (Hands-Free QoL)
                            if (cmd.Id == "combo_hb" && !cmd.Label.Contains("[F1]"))
                            {
                                cmd.Label = "⚡ Combo Hunt+Battle [F1]";
                                modified = true;
                            }
                            else if (cmd.Id == "pray" && !cmd.Label.Contains("[F2]"))
                            {
                                cmd.Label = "Pray [F2]";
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
                    var minigamesGroup = config.Groups.FirstOrDefault(g =>
                        g.Id.Equals("minigames", StringComparison.OrdinalIgnoreCase) ||
                        g.Title.Contains("Minigames", StringComparison.OrdinalIgnoreCase));
                    if (minigamesGroup == null)
                    {
                        config.Groups.Add(CreateMinigamesGroup());
                        modified = true;
                    }
                    else
                    {
                        // Migrate default bet denominations & Bet All if missing
                        if (minigamesGroup.BetAmounts == null || minigamesGroup.BetAmounts.Count == 0)
                        {
                            minigamesGroup.BetAmounts = CreateDefaultBetAmounts();
                            modified = true;
                        }

                        // Migrate snail racing command from owosr -> owosg
                        foreach (var cmd in minigamesGroup.Commands)
                        {
                            if (cmd.Id.Equals("mg_snail", StringComparison.OrdinalIgnoreCase) &&
                                !string.IsNullOrWhiteSpace(cmd.CommandText) &&
                                cmd.CommandText.StartsWith("owosr", StringComparison.OrdinalIgnoreCase))
                            {
                                cmd.CommandText = "owosg" + cmd.CommandText.Substring(5);
                                modified = true;
                            }
                        }
                    }

                    // Check if Gems Combo group exists
                    if (!config.Groups.Any(g => g.Id.Equals("gems_combo", StringComparison.OrdinalIgnoreCase) ||
                                                g.Title.Contains("Đá Quý", StringComparison.OrdinalIgnoreCase)))
                    {
                        config.Groups.Add(CreateGemsComboGroup());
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
                            Label = "⚡ Combo Hunt+Battle [F1]",
                            CooldownSeconds = 15,
                            IsPrimary = true,
                            Sequence = new List<SequenceStep>
                            {
                                new() { CommandText = "owoh", DelayAfterMs = 1200 },
                                new() { CommandText = "owob", DelayAfterMs = 0 }
                            }
                        },
                        new() { Id = "pray", Label = "Pray [F2]", CommandText = "owopray", CooldownSeconds = 300, IsPrimary = false },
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
                CreateMinigamesGroup(),
                CreateGemsComboGroup()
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
                new() { Id = "hb_check", Label = "Check Huntbot", CommandText = "owo autohunt", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "hb_claim", Label = "Claim Huntbot", CommandText = "owo autohunt claim", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "hb_start_max", Label = "Start Huntbot (Max)", CommandText = "owo autohunt 9999", CooldownSeconds = 10, IsPrimary = false },
                new() { Id = "hb_up_eff", Label = "Up Eff", CommandText = "owo upgrade efficiency 1000", CooldownSeconds = 3, IsPrimary = false },
                new() { Id = "hb_up_dur", Label = "Up Dur", CommandText = "owo upgrade duration 1000", CooldownSeconds = 3, IsPrimary = false },
                new() { Id = "hb_up_gain", Label = "Up Gain", CommandText = "owo upgrade gain 1000", CooldownSeconds = 3, IsPrimary = false },
                new() { Id = "hb_up_exp", Label = "Up Exp", CommandText = "owo upgrade exp 1000", CooldownSeconds = 3, IsPrimary = false },
                new() { Id = "hb_up_radar", Label = "Up Radar", CommandText = "owo upgrade radar 1000", CooldownSeconds = 3, IsPrimary = false }
            }
        };
    }

    public static List<string> CreateDefaultBetAmounts()
    {
        return new List<string> { "100", "1000", "5000", "10000", "50000", "100000", "250000", "all" };
    }

    public static CommandGroup CreateMinigamesGroup()
    {
        return new CommandGroup
        {
            Id = "minigames",
            Title = "🎲 Minigames",
            DisplayOrder = 5,
            BetAmounts = CreateDefaultBetAmounts(),
            Commands = new List<CommandItem>
            {
                new() { Id = "mg_mines", Label = "Mines", CommandText = "owomines 1000", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_highlow", Label = "Highlow", CommandText = "owohl 1000", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_snail", Label = "Đua Ốc Sên", CommandText = "owosg 1000", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_coinflip", Label = "Coinflip", CommandText = "owocf 1000", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_slots", Label = "Slots", CommandText = "owos 1000", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_blackjack", Label = "Blackjack", CommandText = "owobj 1000", CooldownSeconds = 15, IsPrimary = false },
                new() { Id = "mg_lottery", Label = "Lottery", CommandText = "owolottery 1000", CooldownSeconds = 15, IsPrimary = false }
            }
        };
    }

    public static CommandGroup CreateGemsComboGroup()
    {
        return new CommandGroup
        {
            Id = "gems_combo",
            Title = "💎 Combo Đá Quý (Cả 3 loại)",
            DisplayOrder = 6,
            Commands = new List<CommandItem>
            {
                new() { Id = "gem_combo_c", Label = "Combo Common", CommandText = "owo use 051 065 072", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "gem_combo_u", Label = "Combo Uncommon", CommandText = "owo use 052 066 073", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "gem_combo_r", Label = "Combo Rare", CommandText = "owo use 053 067 074", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "gem_combo_e", Label = "Combo Epic", CommandText = "owo use 054 068 075", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "gem_combo_m", Label = "Combo Mythic", CommandText = "owo use 055 069 076", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "gem_combo_l", Label = "Combo Legendary", CommandText = "owo use 056 070 077", CooldownSeconds = 5, IsPrimary = false },
                new() { Id = "gem_combo_f", Label = "Combo Fabled", CommandText = "owo use 057 071 078", CooldownSeconds = 5, IsPrimary = false }
            }
        };
    }
}
