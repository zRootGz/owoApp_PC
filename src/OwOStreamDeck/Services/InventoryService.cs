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
    public event Action<ActiveTeamConfig>? ActiveTeamSynced;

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

    public ActiveTeamConfig? GetActiveTeam()
    {
        lock (_fileLock)
        {
            return _cachedData.ActiveTeam;
        }
    }

    public void SetActiveTeam(ActiveTeamConfig? team)
    {
        lock (_fileLock)
        {
            _cachedData.ActiveTeam = team;
            SaveInventoryInternal(_cachedData);
        }
        InventoryChanged?.Invoke();
        if (team != null)
        {
            ActiveTeamSynced?.Invoke(team);
        }
    }

    public void ClearActiveTeamSlot(int slotNumber)
    {
        lock (_fileLock)
        {
            if (_cachedData.ActiveTeam == null) return;
            switch (slotNumber)
            {
                case 1: _cachedData.ActiveTeam.Slot1 = null; break;
                case 2: _cachedData.ActiveTeam.Slot2 = null; break;
                case 3: _cachedData.ActiveTeam.Slot3 = null; break;
            }
            SaveInventoryInternal(_cachedData);
        }
        InventoryChanged?.Invoke();
    }

    public List<PetItem> GetPets()
    {
        lock (_fileLock)
        {
            return _cachedData.Pets
                .Where(p => !WeaponPetBlacklist.Contains(p.Name) && !p.Name.Equals("question", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.RarityRank)
                .ThenBy(p => p.Name)
                .ToList();
        }
    }

    /// <summary>
    /// Returns a case-insensitive map of equipped weapon IDs to a display badge (e.g. "Slot 1: snowman")
    /// derived from ActiveTeam.
    /// </summary>
    public Dictionary<string, string> GetEquippedWeaponMap()
    {
        lock (_fileLock)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var team = _cachedData.ActiveTeam;
            if (team == null) return map;

            void AddSlot(int slotNum, TeamSlotInfo? slot)
            {
                if (slot != null && !string.IsNullOrWhiteSpace(slot.WeaponId))
                {
                    string cleanId = slot.WeaponId.Trim().ToUpperInvariant();
                    string pet = string.IsNullOrWhiteSpace(slot.AnimalName) ? "?" : slot.AnimalName;
                    map[cleanId] = $"Slot {slotNum}: {pet}";
                }
            }

            AddSlot(1, team.Slot1);
            AddSlot(2, team.Slot2);
            AddSlot(3, team.Slot3);

            return map;
        }
    }

    /// <summary>
    /// Removes a single weapon by ID while preserving pets, items, and active team (FR-021).
    /// </summary>
    public bool RemoveWeapon(string weaponId)
    {
        if (string.IsNullOrWhiteSpace(weaponId)) return false;

        bool removed;
        lock (_fileLock)
        {
            int removedCount = _cachedData.Weapons.RemoveAll(w =>
                string.Equals(w.Id, weaponId.Trim(), StringComparison.OrdinalIgnoreCase));
            removed = removedCount > 0;
            if (removed)
            {
                SaveInventoryInternal(_cachedData);
            }
        }

        if (removed)
        {
            InventoryChanged?.Invoke();
        }
        return removed;
    }

    /// <summary>
    /// Clears only the weapons collection while preserving pets, battle counts, items, and active team (FR-021).
    /// </summary>
    public int ClearWeaponsOnly()
    {
        int count;
        lock (_fileLock)
        {
            count = _cachedData.Weapons.Count;
            if (count > 0)
            {
                _cachedData.Weapons.Clear();
                SaveInventoryInternal(_cachedData);
            }
        }

        if (count > 0)
        {
            InventoryChanged?.Invoke();
        }
        return count;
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
    /// Removes scrap data (#05 - 6, weapon names incorrectly stored as pets, placeholder questions, etc.)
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
            !WeaponPetBlacklist.Contains(p.Name) &&
            !p.Name.Equals("question", StringComparison.OrdinalIgnoreCase) &&
            !p.Name.Equals("?")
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
            ActiveTeam = null,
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
            _cachedData.Pets.Clear();
            _cachedData.Weapons.Clear();
            _cachedData.Items.Clear();
            _cachedData.ActiveTeam = null;
            _cachedData.LastSync = null;
            SaveInventoryInternal(_cachedData);
        }
        InventoryChanged?.Invoke();
    }

    /// <summary>
    /// Reads text from the Windows Clipboard and parses OwO zoo/weapon/inventory/team data.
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
    /// Parses OwO text (owow, owozoo, owoinv, owot) using staged/transactional extraction so parse errors
    /// never corrupt existing inventory data. Supports multi-page upsert by weapon ID (FR-008–FR-013).
    /// </summary>
    public SyncResult ParseTextAndSync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new SyncResult
            {
                Success = false,
                Message = "⚠️ Không có dữ liệu để đồng bộ!"
            };
        }

        try
        {
            DateTime now = DateTime.Now;

            // 1. Try parsing as Team View message (owot / owo team) into staged object first
            if (TryExtractTeamOutput(text, now, out var stagedTeam, out int teamPetsFound))
            {
                lock (_fileLock)
                {
                    if (stagedTeam != null)
                    {
                        CommitActiveTeam(stagedTeam, now);
                    }
                }

                InventoryChanged?.Invoke();
                if (stagedTeam != null)
                {
                    ActiveTeamSynced?.Invoke(stagedTeam);
                }

                return new SyncResult
                {
                    Success = true,
                    PetsFound = teamPetsFound,
                    Message = $"✅ Đã đồng bộ đội hình hiện tại ({teamPetsFound} thú) thành công!"
                };
            }

            // 2. Stage weapon, pet, and item candidates without mutating _cachedData yet
            var excludedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "id", "level", "lvl", "xp", "page", "total", "zoo", "inventory", "team", "weapon", "weapons",
                "lootbox", "crate", "gem", "ring", "shard", "ticket", "streak", "cash", "cowoncy", "none",
                "question", "common", "uncommon", "rare", "epic", "mythic", "legendary", "fabled",
                "patreon", "cpatreon", "hidden", "special"
            };

            var stagedWeapons = new Dictionary<string, (string Name, string? Rarity, string? Quality)>(StringComparer.OrdinalIgnoreCase);
            var stagedPetsAndItems = new List<(string Name, int Count, string? Rarity)>();
            var stagedFallbackPets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Primary OwO Weapon Regex (supports both standard <:rarity:id> and animated <a:rarity:id> emotes)
            var owoWeaponRegex = new Regex(
                @"`(?<id>[A-Z0-9]{4,12})`\s+<a?:(?<rarity>[a-z]+):\d+>(?:<a?:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*(?:\s+(?<quality>[\d.]+%))?",
                RegexOptions.IgnoreCase);

            // Alternate Markdown Weapon Regex (no rarity emote, optional quality)
            var altWeaponRegex = new Regex(
                @"`(?<id>[A-Z0-9]{4,12})`(?:\s*<a?:[^>]+>)*\s+\*\*(?<name>[^*]+)\*\*(?:\s+(?<quality>[\d.]+%))?",
                RegexOptions.IgnoreCase);

            // Plain-text rendered Weapon Line Regex (requires at least one digit in ID to prevent matching normal words)
            var plainWeaponRegex = new Regex(
                @"^(?:(?<rarity>fabled|legendary|mythic|epic|rare|uncommon|common)\s+)?(?<id>(?=[A-Z0-9]*\d)[A-Z0-9]{4,12})\s+(?<name>[A-Za-z][A-Za-z0-9\s'’\-]{1,40}?)\s+(?<quality>[\d.]+%)\s*$",
                RegexOptions.IgnoreCase);

            var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            var nonWeaponLines = new List<string>();

            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var match = owoWeaponRegex.Match(line);
                if (match.Success)
                {
                    string id = match.Groups["id"].Value.Trim().ToUpperInvariant();
                    string rarity = match.Groups["rarity"].Value.Trim().ToLowerInvariant();
                    string name = match.Groups["name"].Value.Trim();
                    string? quality = match.Groups["quality"].Success ? match.Groups["quality"].Value.Trim() : null;

                    if (!excludedWords.Contains(id) && !stagedWeapons.ContainsKey(id))
                    {
                        stagedWeapons[id] = (name, rarity, quality);
                    }
                    continue;
                }

                var altMatch = altWeaponRegex.Match(line);
                if (altMatch.Success && line.Contains('`'))
                {
                    string id = altMatch.Groups["id"].Value.Trim().ToUpperInvariant();
                    string name = altMatch.Groups["name"].Value.Trim();
                    string? quality = altMatch.Groups["quality"].Success ? altMatch.Groups["quality"].Value.Trim() : null;

                    if (!excludedWords.Contains(id) && !stagedWeapons.ContainsKey(id))
                    {
                        stagedWeapons[id] = (name, null, quality);
                    }
                    continue;
                }

                var plainMatch = plainWeaponRegex.Match(line);
                if (plainMatch.Success)
                {
                    string id = plainMatch.Groups["id"].Value.Trim().ToUpperInvariant();
                    string? rarity = plainMatch.Groups["rarity"].Success ? plainMatch.Groups["rarity"].Value.Trim().ToLowerInvariant() : null;
                    string name = plainMatch.Groups["name"].Value.Trim();
                    string quality = plainMatch.Groups["quality"].Value.Trim();

                    if (!excludedWords.Contains(id) && !stagedWeapons.ContainsKey(id))
                    {
                        stagedWeapons[id] = (name, rarity, quality);
                    }
                    continue;
                }

                if (line.Contains("Weapons", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Weapon Filters", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                nonWeaponLines.Add(line);
            }

            // Parse Zoo & Inventory lines into staged list
            foreach (var line in nonWeaponLines)
            {
                string? lineRarity = null;
                var rarityMatch = Regex.Match(line, @"^<a?:(?<rarity>[a-z]+):\d+>", RegexOptions.IgnoreCase);
                if (rarityMatch.Success)
                {
                    lineRarity = rarityMatch.Groups["rarity"].Value.ToLowerInvariant();
                }

                var tokenRegex = new Regex(
                    @"(?::(?<name>[a-zA-Z0-9_\-]+):|<a?:(?<name>[a-zA-Z0-9_\-]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)",
                    RegexOptions.IgnoreCase);

                var tokenMatches = tokenRegex.Matches(line);
                foreach (Match m in tokenMatches)
                {
                    string name = m.Groups["name"].Value.Trim().ToLowerInvariant();
                    string rawCount = m.Groups["count"].Value;
                    int count = HasSuperscript(rawCount) ? ParseSuperscript(rawCount) : (int.TryParse(rawCount, out int c) ? c : 0);

                    if (IsValidPetOrItemName(name, excludedWords))
                    {
                        stagedPetsAndItems.Add((name, count, lineRarity));
                    }
                }

                if (tokenMatches.Count == 0)
                {
                    string lineWithoutEmotes = Regex.Replace(line, @"<a?:[a-zA-Z0-9_\-]+:\d+>", " ");
                    var altTokenRegex = new Regex(
                        @"(?:\b(?<name>[a-zA-Z0-9_\-]+)\b)\s*(?:x|:)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)",
                        RegexOptions.IgnoreCase);

                    var altMatches = altTokenRegex.Matches(lineWithoutEmotes);
                    foreach (Match m in altMatches)
                    {
                        string name = m.Groups["name"].Value.Trim().ToLowerInvariant();
                        string rawCount = m.Groups["count"].Value;
                        int count = HasSuperscript(rawCount) ? ParseSuperscript(rawCount) : (int.TryParse(rawCount, out int c) ? c : 0);

                        if (IsValidPetOrItemName(name, excludedWords))
                        {
                            stagedPetsAndItems.Add((name, count, lineRarity));
                        }
                    }
                }
            }

            // Fallback team pet extraction if embedded in generic text
            var teamRegex = new Regex(@"(?:slot\s*(\d)|(\d)\.|\bteam\b)\s*[:\-\]]?\s*([a-zA-Z0-9_\-]+)", RegexOptions.IgnoreCase);
            var teamMatches = teamRegex.Matches(string.Join("\n", nonWeaponLines));
            foreach (Match m in teamMatches)
            {
                string petName = m.Groups[3].Value.Trim().ToLowerInvariant();
                if (IsValidPetOrItemName(petName, excludedWords))
                {
                    stagedFallbackPets.Add(petName);
                }
            }

            if (stagedWeapons.Count == 0 && stagedPetsAndItems.Count == 0 && stagedFallbackPets.Count == 0)
            {
                return new SyncResult
                {
                    Success = false,
                    Message = "⚠️ Không tìm thấy dữ liệu OwO hợp lệ trong Clipboard!"
                };
            }

            // 3. Commit staged records atomically under lock
            int petsFound = 0;
            int weaponsFound = 0;
            int itemsFound = 0;

            lock (_fileLock)
            {
                bool hasChanges = false;

                foreach (var kvp in stagedWeapons)
                {
                    UpsertWeapon(kvp.Key, kvp.Value.Name, kvp.Value.Rarity, kvp.Value.Quality, now, ref weaponsFound, ref hasChanges);
                }

                foreach (var (name, count, rarity) in stagedPetsAndItems)
                {
                    UpsertPetOrItem(name, count, rarity, now, ref petsFound, ref itemsFound, ref hasChanges);
                }

                foreach (var petName in stagedFallbackPets)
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
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"ParseTextAndSync error: {ex.Message}");
            return new SyncResult
            {
                Success = false,
                Message = $"⚠️ Lỗi phân tích dữ liệu OwO (dữ liệu cũ vẫn an toàn): {ex.Message}"
            };
        }
    }

    private static bool TryExtractTeamOutput(string text, DateTime now, out ActiveTeamConfig? teamConfig, out int teamPetsFound)
    {
        teamConfig = null;
        teamPetsFound = 0;

        bool isTeamHeader = text.Contains("'s team", StringComparison.OrdinalIgnoreCase) ||
                            text.Contains("'s Team", StringComparison.OrdinalIgnoreCase) ||
                            text.Contains("Team Filters", StringComparison.OrdinalIgnoreCase);

        var team = new ActiveTeamConfig { LastUpdated = now };
        var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        var bracketSlotRegex = new Regex(@"^\s*\[(?<slot>[1-3])\]\s*(?:<[^>]+>\s*)?(?<pet>[a-zA-Z0-9_\-]+)", RegexOptions.IgnoreCase);
        var weaponRegex = new Regex(@"(?:(?<weaponId>[A-Z0-9]{6})\s+[\d.]+%|`(?<weaponId>[A-Z0-9]{4,12})`|\[(?<weaponId>[A-Z0-9]{4,12})\])", RegexOptions.IgnoreCase);

        for (int i = 0; i < lines.Length; i++)
        {
            var bm = bracketSlotRegex.Match(lines[i]);
            if (bm.Success)
            {
                int slotNum = int.Parse(bm.Groups["slot"].Value);
                string animalName = bm.Groups["pet"].Value.Trim().ToLowerInvariant();
                string? weaponId = null;

                if (i + 1 < lines.Length && !bracketSlotRegex.IsMatch(lines[i + 1]))
                {
                    var weaponMatches = weaponRegex.Matches(lines[i + 1]);
                    foreach (Match wm in weaponMatches)
                    {
                        if (wm.Success && wm.Groups["weaponId"].Success)
                        {
                            string candidate = wm.Groups["weaponId"].Value.Trim().ToUpperInvariant();
                            if (!candidate.Equals("WEAPON", StringComparison.OrdinalIgnoreCase))
                            {
                                weaponId = candidate;
                                break;
                            }
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(animalName) && animalName.Length >= 2)
                {
                    SetStagedSlot(team, slotNum, animalName, weaponId);
                    teamPetsFound++;
                }
            }
        }

        if (teamPetsFound == 0)
        {
            var slotRegex = new Regex(
                @"^\s*(?<slot>[1-3])\.\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*\*\*(?<name>[^*]+)\*\*(?:[ \t]+.*?(?:`(?<weapon>[A-Z0-9]{4,12})`|\[(?<weapon>[A-Z0-9]{4,12})\]))?",
                RegexOptions.IgnoreCase);

            foreach (var line in lines)
            {
                var match = slotRegex.Match(line);
                if (match.Success)
                {
                    int slotNum = int.Parse(match.Groups["slot"].Value);
                    string animalName = match.Groups["name"].Value.Trim().ToLowerInvariant();
                    string? weaponId = match.Groups["weapon"].Success ? match.Groups["weapon"].Value.Trim().ToUpperInvariant() : null;

                    if (!string.IsNullOrWhiteSpace(animalName) && animalName.Length >= 2)
                    {
                        SetStagedSlot(team, slotNum, animalName, weaponId);
                        teamPetsFound++;
                    }
                }
            }
        }

        if (teamPetsFound > 0 || isTeamHeader)
        {
            teamConfig = team;
            return true;
        }

        return false;
    }

    private static void SetStagedSlot(ActiveTeamConfig team, int slotNum, string animalName, string? weaponId)
    {
        var slotInfo = new TeamSlotInfo
        {
            AnimalName = animalName,
            WeaponId = string.IsNullOrWhiteSpace(weaponId) ? null : weaponId
        };

        switch (slotNum)
        {
            case 1: team.Slot1 = slotInfo; break;
            case 2: team.Slot2 = slotInfo; break;
            case 3: team.Slot3 = slotInfo; break;
        }
    }

    private void CommitActiveTeam(ActiveTeamConfig team, DateTime now)
    {
        void EnsurePet(TeamSlotInfo? slot)
        {
            if (slot == null || string.IsNullOrWhiteSpace(slot.AnimalName)) return;
            var existingPet = _cachedData.Pets.FirstOrDefault(p =>
                string.Equals(p.Name, slot.AnimalName, StringComparison.OrdinalIgnoreCase));
            if (existingPet == null)
            {
                _cachedData.Pets.Add(new PetItem
                {
                    Name = slot.AnimalName,
                    Count = 1,
                    BattleCount = 0,
                    LastSeen = now
                });
            }
            else
            {
                existingPet.LastSeen = now;
            }
        }

        EnsurePet(team.Slot1);
        EnsurePet(team.Slot2);
        EnsurePet(team.Slot3);

        _cachedData.ActiveTeam = team;
        _cachedData.LastSync = now;
        SaveInventoryInternal(_cachedData);
    }

    private static bool HasSuperscript(string s) =>
        s.Any(c => c is >= '⁰' and <= '⁹' or '¹' or '²' or '³');

    private static bool IsValidPetOrItemName(string name, HashSet<string> excludedWords)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length < 2) return false;
        if (name.Equals("question", StringComparison.OrdinalIgnoreCase) || name.Equals("?")) return false;
        if (int.TryParse(name, out _)) return false;
        if (excludedWords.Contains(name)) return false;
        if (WeaponPetBlacklist.Contains(name)) return false;
        return true;
    }

    private void UpsertPetOrItem(string name, int count, string? rarity, DateTime now, ref int petsFound, ref int itemsFound, ref bool hasChanges)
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
            // Pet: PRESERVE existing battle_count!
            var pet = _cachedData.Pets.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (pet != null)
            {
                pet.Count = count;
                if (!string.IsNullOrWhiteSpace(rarity))
                    pet.Rarity = rarity;
                pet.LastSeen = now;
            }
            else
            {
                _cachedData.Pets.Add(new PetItem
                {
                    Name = name,
                    Count = count,
                    Rarity = rarity,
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
