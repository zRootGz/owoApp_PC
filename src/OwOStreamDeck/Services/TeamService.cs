using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using OwOStreamDeck.Models;

namespace OwOStreamDeck.Services;

public record DeployStep(string CommandText, string Description);

public class TeamService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true
    };

    public static string GetConfigPath()
    {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "teams.json");
    }

    public static TeamConfig LoadTeamConfig(string? configPath = null)
    {
        string path = configPath ?? GetConfigPath();

        try
        {
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<TeamConfig>(json, JsonOptions);
                if (config != null && config.Presets.Count > 0)
                {
                    return config;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load teams from {path}: {ex.Message}");
        }

        // Fallback: create default preset configuration
        var defaultConfig = CreateDefaultConfig();
        SaveTeamConfig(defaultConfig, path);
        return defaultConfig;
    }

    public static void SaveTeamConfig(TeamConfig config, string? configPath = null)
    {
        string path = configPath ?? GetConfigPath();
        try
        {
            string json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save teams config to {path}: {ex.Message}");
        }
    }

    public static TeamConfig CreateDefaultConfig()
    {
        return new TeamConfig
        {
            ActivePresetId = "default_team",
            Presets = new List<TeamPreset>
            {
                new TeamPreset
                {
                    Id = "default_team",
                    Name = "Team Mặc Định",
                    Slots = new List<TeamSlot>
                    {
                        new() { SlotNumber = 1, Role = "Tanker", AnimalName = "cow", WeaponId = "" },
                        new() { SlotNumber = 2, Role = "Damage", AnimalName = "wolf", WeaponId = "" },
                        new() { SlotNumber = 3, Role = "Support", AnimalName = "cat", WeaponId = "" }
                    }
                }
            }
        };
    }

    public static string SanitizeAnimalName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        // Remove newlines, tabs, and non-printable control characters
        string sanitized = Regex.Replace(raw, @"[\r\n\t]", "").Trim();
        return sanitized;
    }

    public static string SanitizeWeaponId(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        string trimmed = raw.Trim();

        // 1. If starts with '#' (e.g. "#G7UM0G - Bow" or "#104")
        if (trimmed.StartsWith('#'))
        {
            string before = trimmed.Contains('-') ? trimmed.Split('-')[0] : trimmed;
            return Regex.Replace(before, @"[#`\[\]:\s\r\n\t]", "").Trim().ToUpperInvariant();
        }

        // 2. If formatted as "[MYTHIC] Culling Scythe (89.5%) - G7UM0G"
        int dashIdx = trimmed.LastIndexOf('-');
        if (dashIdx >= 0)
        {
            string afterDash = Regex.Replace(trimmed[(dashIdx + 1)..], @"[#`\[\]:\s\r\n\t]", "").Trim();
            if (Regex.IsMatch(afterDash, @"^[A-Z0-9]{2,12}$", RegexOptions.IgnoreCase))
            {
                return afterDash.ToUpperInvariant();
            }
        }

        // 3. Fallback for clean ID string (e.g. "G7UM0G" or "104")
        string cleaned = Regex.Replace(trimmed, @"[#`\[\]:\s\r\n\t]", "").Trim();
        return cleaned.ToUpperInvariant();
    }

    public static List<DeployStep> BuildDeploymentQueue(List<TeamSlot> slots)
    {
        var steps = new List<DeployStep>();
        var orderedSlots = slots.OrderBy(s => s.SlotNumber).ToList();

        // 1. Add animals sequentially: owo team add <animal>
        foreach (var slot in orderedSlots)
        {
            string animal = SanitizeAnimalName(slot.AnimalName);
            if (!string.IsNullOrEmpty(animal))
            {
                steps.Add(new DeployStep($"owo team add {animal}", $"Thêm thú {slot.Role}: {animal}"));
            }
        }

        // 2. Equip weapons sequentially: owo equip <weaponId> <animal>
        foreach (var slot in orderedSlots)
        {
            string animal = SanitizeAnimalName(slot.AnimalName);
            string weapon = SanitizeWeaponId(slot.WeaponId);

            if (!string.IsNullOrEmpty(animal) && !string.IsNullOrEmpty(weapon))
            {
                steps.Add(new DeployStep($"owo equip {weapon} {animal}", $"Trang bị #{weapon} cho {animal}"));
            }
        }

        return steps;
    }

    public static List<DeployStep> BuildClearTeamQueue(List<TeamSlot> slots, ActiveTeamConfig? activeTeam = null)
    {
        var steps = new List<DeployStep>();

        // Prioritize non-empty animals from ActiveTeamConfig when available (US4)
        if (activeTeam != null &&
            (!string.IsNullOrWhiteSpace(activeTeam.Slot1?.AnimalName) ||
             !string.IsNullOrWhiteSpace(activeTeam.Slot2?.AnimalName) ||
             !string.IsNullOrWhiteSpace(activeTeam.Slot3?.AnimalName)))
        {
            if (!string.IsNullOrWhiteSpace(activeTeam.Slot1?.AnimalName))
            {
                string a1 = SanitizeAnimalName(activeTeam.Slot1.AnimalName);
                if (!string.IsNullOrEmpty(a1))
                {
                    steps.Add(new DeployStep($"owo team remove {a1}", $"Gỡ thú Slot 1: {a1}"));
                }
            }
            if (!string.IsNullOrWhiteSpace(activeTeam.Slot2?.AnimalName))
            {
                string a2 = SanitizeAnimalName(activeTeam.Slot2.AnimalName);
                if (!string.IsNullOrEmpty(a2))
                {
                    steps.Add(new DeployStep($"owo team remove {a2}", $"Gỡ thú Slot 2: {a2}"));
                }
            }
            if (!string.IsNullOrWhiteSpace(activeTeam.Slot3?.AnimalName))
            {
                string a3 = SanitizeAnimalName(activeTeam.Slot3.AnimalName);
                if (!string.IsNullOrEmpty(a3))
                {
                    steps.Add(new DeployStep($"owo team remove {a3}", $"Gỡ thú Slot 3: {a3}"));
                }
            }

            if (steps.Count > 0)
            {
                return steps;
            }
        }

        var orderedSlots = slots.OrderBy(s => s.SlotNumber).ToList();

        // Remove animals sequentially: owo team remove <animal>
        foreach (var slot in orderedSlots)
        {
            string animal = SanitizeAnimalName(slot.AnimalName);
            if (!string.IsNullOrEmpty(animal))
            {
                steps.Add(new DeployStep($"owo team remove {animal}", $"Gỡ thú {slot.Role}: {animal}"));
            }
        }

        return steps;
    }

    public static async Task<bool> ExecuteDeploymentAsync(
        List<DeployStep> steps,
        IntPtr discordHwnd,
        Action<int, int, string> onProgress,
        CancellationToken cancellationToken,
        int delayMs = 2500)
    {
        if (steps == null || steps.Count == 0)
            return false;

        for (int i = 0; i < steps.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                return false;

            var step = steps[i];
            onProgress(i + 1, steps.Count, step.Description);

            bool sent = InputService.SendCommandToDiscord(step.CommandText, discordHwnd);
            if (!sent)
                return false;

            // Safe delay (default 2500ms / 2.5s) between commands to comply with OwO anti-flood limits
            if (i < steps.Count - 1)
            {
                try
                {
                    await Task.Delay(delayMs, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
