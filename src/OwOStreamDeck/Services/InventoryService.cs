using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using OwOStreamDeck.Models;

namespace OwOStreamDeck.Services;

public class SyncResult
{
    public bool Success { get; set; }
    public int PetsFound { get; set; }
    public int WeaponsFound { get; set; }
    public int ItemsFound { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class InventoryService
{
    private static readonly object _fileLock = new();
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly HashSet<string> WeaponPetBlacklist = new(StringComparer.OrdinalIgnoreCase)
    {
        "claw", "dagger", "axe", "crossbow", "bow", "tithe", "fish", "scythe",
        "sword", "aegis", "staff", "gaze", "banner", "corruption", "hammer",
        "wand", "shield", "mace", "blade", "spear", "greatsword"
    };

    private static InventoryService? _instance;
    public static InventoryService Instance => _instance ??= new InventoryService();

    private InventoryData _cachedData;

    public event Action? InventoryChanged;

    public InventoryService()
    {
        _cachedData = LoadInventory();
    }

    private static string GetFilePath() =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "inventory.json");

    public InventoryData GetInventory()
    {
        lock (_fileLock)
        {
            return _cachedData;
        }
    }

    public List<PetItem> GetPets()
    {
        lock (_fileLock)
        {
            return _cachedData.Pets
                .Where(p => !WeaponPetBlacklist.Contains(p.Name))
                .OrderBy(p => p.Name)
                .ToList();
        }
    }

    /// <summary>
    /// Returns weapons sorted by RarityRank descending, then QualityValue descending, then Name (FR-009).
    /// Filters out invalid or scrap weapons.
    /// </summary>
    public List<WeaponItem> GetWeapons()
    {
        lock (_fileLock)
        {
            return _cachedData.Weapons
                .Where(w => !w.Id.StartsWith("#") && Regex.IsMatch(w.Id, @"^[A-Z0-9]{4,12}$"))
                .OrderByDescending(w => w.RarityRank)
                .ThenByDescending(w => w.QualityValue)
                .ThenBy(w => w.Name)
                .ToList();
        }
    }

    private InventoryData LoadInventory()
    {
        lock (_fileLock)
        {
            string path = GetFilePath();
            if (!File.Exists(path))
            {
                var defaultData = CreateDefaultInventory();
                SaveInventoryInternal(defaultData);
                return defaultData;
            }

            try
            {
                string json = File.ReadAllText(path);
                var data = JsonSerializer.Deserialize<InventoryData>(json, _jsonOptions);
                if (data == null)
                {
                    data = CreateDefaultInventory();
                    SaveInventoryInternal(data);
                }
                data.Pets ??= new List<PetItem>();
                data.Weapons ??= new List<WeaponItem>();
                data.Items ??= new List<InventoryItem>();

                if (SanitizeData(data))
                {
                    SaveInventoryInternal(data);
                }

                return data;
            }
            catch (Exception)
            {
                try
                {
                    string backupPath = $"{path}.corrupt_{DateTime.Now:yyyyMMddHHmmss}.bak";
                    File.Copy(path, backupPath, true);
                }
                catch
                {
                }

                var fresh = CreateDefaultInventory();
                SaveInventoryInternal(fresh);
                return fresh;
            }
        }
    }

    /// <summary>
    /// Removes scrap data (#05 - 6, weapon names incorrectly stored as pets, etc.)
    /// </summary>
    private static bool SanitizeData(InventoryData data)
    {
        bool modified = false;

        // Clean weapons
        var validWeapons = data.Weapons.Where(w =>
            !string.IsNullOrWhiteSpace(w.Id) &&
            !w.Id.StartsWith("#") &&
            Regex.IsMatch(w.Id, @"^[A-Z0-9]{4,12}$") &&
            !string.IsNullOrWhiteSpace(w.Name) &&
            w.Name.Length > 1 &&
            !char.IsDigit(w.Name[0])
        ).ToList();

        if (validWeapons.Count != data.Weapons.Count)
        {
            data.Weapons = validWeapons;
            modified = true;
        }

        // Clean pets
        var validPets = data.Pets.Where(p =>
            !string.IsNullOrWhiteSpace(p.Name) &&
            !WeaponPetBlacklist.Contains(p.Name)
        ).ToList();

        if (validPets.Count != data.Pets.Count)
        {
            data.Pets = validPets;
            modified = true;
        }

        return modified;
    }

    private static InventoryData CreateDefaultInventory()
    {
        return new InventoryData
        {
            LastSync = null,
            Pets = new List<PetItem>(),
            Weapons = new List<WeaponItem>(),
            Items = new List<InventoryItem>()
        };
    }

    private void SaveInventoryInternal(InventoryData data)
    {
        string path = GetFilePath();
        string json = JsonSerializer.Serialize(data, _jsonOptions);
        File.WriteAllText(path, json);
    }

    public void SaveInventory()
    {
        lock (_fileLock)
        {
            SaveInventoryInternal(_cachedData);
        }
        InventoryChanged?.Invoke();
    }

    /// <summary>
    /// Clears armory and resets counts with user confirmation (FR-008).
    /// </summary>
    public void ClearInventory()
    {
        lock (_fileLock)
        {
            _cachedData.Weapons.Clear();
            _cachedData.Items.Clear();
            _cachedData.LastSync = null;
            SaveInventoryInternal(_cachedData);
        }
        InventoryChanged?.Invoke();
    }

    /// <summary>
    /// Reads text from the Windows Clipboard and parses OwO zoo/weapon/inventory data.
    /// </summary>
    public SyncResult ParseAndSyncClipboard()
    {
        string text = string.Empty;
        try
        {
            if (Clipboard.ContainsText())
            {
                text = Clipboard.GetText();
            }
        }
        catch (Exception ex)
        {
            return new SyncResult
            {
                Success = false,
                Message = $"⚠️ Không thể đọc Clipboard: {ex.Message}"
            };
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return new SyncResult
            {
                Success = false,
                Message = "⚠️ Clipboard hiện đang trống!"
            };
        }

        return ParseTextAndSync(text);
    }

    /// <summary>
    /// Parses OwO text (owow, owozoo, owoinv, owot) and updates inventory while preserving battle counts.
    /// Supports multi-page upsert by weapon ID (FR-005, FR-006, FR-007, FR-013).
    /// </summary>
    public SyncResult ParseTextAndSync(string text)
    {
        int petsFound = 0;
        int weaponsFound = 0;
        int itemsFound = 0;

        lock (_fileLock)
        {
            bool hasChanges = false;
            DateTime now = DateTime.Now;

            var excludedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "id", "level", "lvl", "xp", "page", "total", "zoo", "inventory", "team", "weapon", "weapons",
                "lootbox", "crate", "gem", "ring", "shard", "ticket", "streak", "cash", "cowoncy", "none"
            };

            var seenWeaponIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Primary OwO Weapon Regex with Named Groups:
            // `(?<id>[A-Z0-9]{4,12})`\s+<:(?<rarity>[a-z]+):\d+>(?:<:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*\s+(?<quality>[\d.]+%)
            var owoWeaponRegex = new Regex(
                @"`(?<id>[A-Z0-9]{4,12})`\s+<:(?<rarity>[a-z]+):\d+>(?:<:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*\s+(?<quality>[\d.]+%)",
                RegexOptions.IgnoreCase);

            var altWeaponRegex = new Regex(
                @"`(?<id>[A-Z0-9]{4,12})`(?:\s*<:[^>]+>)*\s+\*\*(?<name>[^*]+)\*\*(?:\s+(?<quality>[\d.]+%)?)",
                RegexOptions.IgnoreCase);

            // Split into lines to cleanly separate weapon lines from pet/item lines
            var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);

            var nonWeaponLines = new List<string>();

            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;

                // Check for weapon lines
                var match = owoWeaponRegex.Match(line);
                if (match.Success)
                {
                    string id = match.Groups["id"].Value.Trim().ToUpperInvariant();
                    string rarity = match.Groups["rarity"].Value.Trim().ToLowerInvariant();
                    string name = match.Groups["name"].Value.Trim();
                    string quality = match.Groups["quality"].Value.Trim();

                    if (!excludedWords.Contains(id) && seenWeaponIds.Add(id))
                    {
                        UpsertWeapon(id, name, rarity, quality, now, ref weaponsFound, ref hasChanges);
                    }
                    continue; // Skip processing this line as zoo or team
                }

                var altMatch = altWeaponRegex.Match(line);
                if (altMatch.Success && line.Contains('`'))
                {
                    string id = altMatch.Groups["id"].Value.Trim().ToUpperInvariant();
                    string name = altMatch.Groups["name"].Value.Trim();
                    string quality = altMatch.Groups["quality"].Value.Trim();

                    if (!excludedWords.Contains(id) && seenWeaponIds.Add(id))
                    {
                        UpsertWeapon(id, name, null, quality, now, ref weaponsFound, ref hasChanges);
                    }
                    continue; // Skip processing this line as zoo or team
                }

                // If line mentions weapons header, skip
                if (line.Contains("Weapons", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Weapon Filters", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                nonWeaponLines.Add(line);
            }

            string remainingText = string.Join("\n", nonWeaponLines);

            // 2. Parse Zoo with Unicode Superscripts: e.g. :dog:⁵ or <:dog:123>¹²
            var superscriptRegex = new Regex(
                @"(?::(?<name>[a-zA-Z0-9_\-]+):|<:(?<name>[a-zA-Z0-9_\-]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+)",
                RegexOptions.IgnoreCase);

            var superMatches = superscriptRegex.Matches(remainingText);
            foreach (Match m in superMatches)
            {
                string name = m.Groups["name"].Value.Trim().ToLowerInvariant();
                int count = ParseSuperscript(m.Groups["count"].Value);
                if (count > 0 && IsValidPetOrItemName(name, excludedWords))
                {
                    UpsertPetOrItem(name, count, now, ref petsFound, ref itemsFound, ref hasChanges);
                }
            }

            // 3. Parse Zoo standard count: <:cow:123> cow x5 / cow x5 / cow: 5
            var zooRegex = new Regex(
                @"(?:<:(?<name>[a-zA-Z0-9_\-]+):\d+>|:(?<name>[a-zA-Z0-9_\-]+):|(?:\b(?<name>[a-zA-Z0-9_\-]+)\b))\s*(?:x|:)\s*(?<count>\d+)",
                RegexOptions.IgnoreCase);

            var zooMatches = zooRegex.Matches(remainingText);
            foreach (Match m in zooMatches)
            {
                string name = m.Groups["name"].Value.Trim().ToLowerInvariant();
                if (int.TryParse(m.Groups["count"].Value, out int count) && IsValidPetOrItemName(name, excludedWords))
                {
                    UpsertPetOrItem(name, count, now, ref petsFound, ref itemsFound, ref hasChanges);
                }
            }

            // 4. Parse Team: Slot 1: cow / 1. cow / Slot 1 - cow
            var teamRegex = new Regex(@"(?:slot\s*(\d)|(\d)\.|\bteam\b)\s*[:\-\]]?\s*([a-zA-Z0-9_\-]+)", RegexOptions.IgnoreCase);
            var teamMatches = teamRegex.Matches(remainingText);
            foreach (Match m in teamMatches)
            {
                string petName = m.Groups[3].Value.Trim().ToLowerInvariant();
                if (IsValidPetOrItemName(petName, excludedWords))
                {
                    var pet = _cachedData.Pets.FirstOrDefault(p => string.Equals(p.Name, petName, StringComparison.OrdinalIgnoreCase));
                    if (pet == null)
                    {
                        _cachedData.Pets.Add(new PetItem
                        {
                            Name = petName,
                            Count = 1,
                            BattleCount = 0,
                            LastSeen = now
                        });
                        petsFound++;
                        hasChanges = true;
                    }
                }
            }

            if (hasChanges)
            {
                SanitizeData(_cachedData);
                _cachedData.LastSync = now;
                SaveInventoryInternal(_cachedData);
            }
        }

        if (petsFound == 0 && weaponsFound == 0 && itemsFound == 0)
        {
            return new SyncResult
            {
                Success = false,
                Message = "⚠️ Không tìm thấy dữ liệu OwO hợp lệ trong Clipboard!"
            };
        }

        InventoryChanged?.Invoke();

        var details = new List<string>();
        if (petsFound > 0) details.Add($"{petsFound} thú");
        if (weaponsFound > 0) details.Add($"{weaponsFound} vũ khí");
        if (itemsFound > 0) details.Add($"{itemsFound} vật phẩm");

        return new SyncResult
        {
            Success = true,
            PetsFound = petsFound,
            WeaponsFound = weaponsFound,
            ItemsFound = itemsFound,
            Message = $"✅ Đã đồng bộ thành công: {string.Join(", ", details)}!"
        };
    }

    private static bool IsValidPetOrItemName(string name, HashSet<string> excludedWords)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length < 2) return false;
        if (int.TryParse(name, out _)) return false;
        if (excludedWords.Contains(name)) return false;
        if (WeaponPetBlacklist.Contains(name)) return false;
        return true;
    }

    private void UpsertPetOrItem(string name, int count, DateTime now, ref int petsFound, ref int itemsFound, ref bool hasChanges)
    {
        if (name.Contains("box") || name.Contains("crate") || name.Contains("gem") || name.Contains("ring"))
        {
            var item = _cachedData.Items.FirstOrDefault(i => string.Equals(i.Id, name, StringComparison.OrdinalIgnoreCase));
            if (item != null)
            {
                item.Count = count;
            }
            else
            {
                _cachedData.Items.Add(new InventoryItem
                {
                    Id = name,
                    Name = char.ToUpperInvariant(name[0]) + name[1..],
                    Count = count
                });
            }
            itemsFound++;
            hasChanges = true;
        }
        else
        {
            // Pet: PRESERVE existing battle_count! (FR-008, FR-013)
            var pet = _cachedData.Pets.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (pet != null)
            {
                pet.Count = count;
                pet.LastSeen = now;
            }
            else
            {
                _cachedData.Pets.Add(new PetItem
                {
                    Name = name,
                    Count = count,
                    BattleCount = 0,
                    LastSeen = now
                });
            }
            petsFound++;
            hasChanges = true;
        }
    }

    private static int ParseSuperscript(string superscript)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in superscript)
        {
            switch (c)
            {
                case '⁰': sb.Append('0'); break;
                case '¹': sb.Append('1'); break;
                case '²': sb.Append('2'); break;
                case '³': sb.Append('3'); break;
                case '⁴': sb.Append('4'); break;
                case '⁵': sb.Append('5'); break;
                case '⁶': sb.Append('6'); break;
                case '⁷': sb.Append('7'); break;
                case '⁸': sb.Append('8'); break;
                case '⁹': sb.Append('9'); break;
            }
        }
        return int.TryParse(sb.ToString(), out int val) ? val : 0;
    }

    /// <summary>
    /// Multi-page upsert: adds new weapon or updates existing weapon attributes by ID without losing other pages (FR-007).
    /// </summary>
    private void UpsertWeapon(string id, string name, string? rarity, string? quality, DateTime now, ref int weaponsFound, ref bool hasChanges)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 15) return;
        id = id.ToUpperInvariant();

        var existing = _cachedData.Weapons.FirstOrDefault(w => string.Equals(w.Id, id, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            if (!string.IsNullOrWhiteSpace(name))
                existing.Name = name;
            if (!string.IsNullOrWhiteSpace(rarity))
                existing.Rarity = rarity;
            if (!string.IsNullOrWhiteSpace(quality))
                existing.Quality = quality;
            existing.LastSeen = now;
        }
        else
        {
            _cachedData.Weapons.Add(new WeaponItem
            {
                Id = id,
                Name = string.IsNullOrWhiteSpace(name) ? $"Vũ khí #{id}" : name,
                Rarity = rarity,
                Quality = quality,
                LastSeen = now
            });
        }
        weaponsFound++;
        hasChanges = true;
    }

    /// <summary>
    /// Increments battle_count by 1 for all specified pets in active team (FR-012).
    /// </summary>
    public void IncrementBattleCount(IEnumerable<string> petNames)
    {
        lock (_fileLock)
        {
            bool modified = false;
            DateTime now = DateTime.Now;

            foreach (var rawName in petNames)
            {
                if (string.IsNullOrWhiteSpace(rawName)) continue;
                string cleanName = rawName.Trim().ToLowerInvariant();
                if (WeaponPetBlacklist.Contains(cleanName)) continue;

                var pet = _cachedData.Pets.FirstOrDefault(p => string.Equals(p.Name, cleanName, StringComparison.OrdinalIgnoreCase));
                if (pet != null)
                {
                    pet.BattleCount++;
                    pet.LastSeen = now;
                    modified = true;
                }
                else
                {
                    _cachedData.Pets.Add(new PetItem
                    {
                        Name = cleanName,
                        Count = 1,
                        BattleCount = 1,
                        LastSeen = now
                    });
                    modified = true;
                }
            }

            if (modified)
            {
                SaveInventoryInternal(_cachedData);
            }
        }

        InventoryChanged?.Invoke();
    }
}
