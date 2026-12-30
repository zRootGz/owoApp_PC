using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using OwOStreamDeck.Models;
using OwOStreamDeck.Services;

namespace OwOStreamDeck.UI;

public class TeamManagerControl : UserControl
{
    private readonly CooldownManager _cooldownManager;
    private readonly Action<string, bool> _onStatusUpdate;
    private TeamConfig _teamConfig = null!;
    private CancellationTokenSource? _activeDeployCts;

    // Quick Inspection Controls
    private Button _btnViewTeam = null!;
    private Button _btnWeapons = null!;
    private Button _btnZoo = null!;

    // Manual Sync & Clear Inventory Controls
    private Button _btnManualSync = null!;
    private Button _btnClearInventory = null!;

    // Preset Controls
    private ComboBox _cmbPresets = null!;
    private Button _btnSavePreset = null!;

    // 3-Slot ComboBoxes (Upgraded from TextBox per FR-010, FR-011)
    private ComboBox _cmbAnimal1 = null!;
    private ComboBox _cmbWeapon1 = null!;
    private ComboBox _cmbAnimal2 = null!;
    private ComboBox _cmbWeapon2 = null!;
    private ComboBox _cmbAnimal3 = null!;
    private ComboBox _cmbWeapon3 = null!;

    private Button _btnDeployTeam = null!;
    private Button _btnClearTeam = null!;

    public TeamManagerControl(CooldownManager cooldownManager, Action<string, bool> onStatusUpdate)
    {
        _cooldownManager = cooldownManager;
        _onStatusUpdate = onStatusUpdate;

        InitializeControlProperties();
        BuildUI();
        LoadPresets();
        ReloadInventoryDropdowns();

        // Auto-refresh dropdown options when inventory is synchronized
        InventoryService.Instance.InventoryChanged += OnInventoryChanged;
        // Auto-populate slots when battle team is synchronized from Discord (US2)
        InventoryService.Instance.ActiveTeamSynced += OnActiveTeamSynced;

        // If an active team was previously synchronized, populate slots
        var activeTeam = InventoryService.Instance.GetActiveTeam();
        if (activeTeam != null &&
            (!string.IsNullOrWhiteSpace(activeTeam.Slot1?.AnimalName) ||
             !string.IsNullOrWhiteSpace(activeTeam.Slot2?.AnimalName) ||
             !string.IsNullOrWhiteSpace(activeTeam.Slot3?.AnimalName)))
        {
            PopulateSlotsFromActiveTeam(activeTeam);
        }
    }

    private void InitializeControlProperties()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = DarkTheme.WindowBackground;
        Padding = new Padding(12, 6, 12, 6);
    }

    protected override Point ScrollToControl(Control activeControl) => this.AutoScrollPosition;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkTheme.ApplyDarkScrollTheme(Handle);
    }

    private void BuildUI()
    {
        var mainStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Width = 330,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        // 1. Quick Inspection Row (owot, owow, owozoo)
        var inspectionRow = CreateInspectionRow();
        mainStack.Controls.Add(inspectionRow);

        // 2. Manual Clipboard Sync & Clear Inventory Row (FR-008, FR-009)
        var syncActionRow = CreateSyncActionRow();
        mainStack.Controls.Add(syncActionRow);

        // 3. Preset Selection Bar
        var presetRow = CreatePresetRow();
        mainStack.Controls.Add(presetRow);

        // 4. 3-Slot Cards (with Smart ComboBoxes)
        var slot1Card = CreateSlotCard(1, "🛡️ Slot 1: Tanker", out _cmbAnimal1, out _cmbWeapon1);
        var slot2Card = CreateSlotCard(2, "⚔️ Slot 2: Damage (Sát thương)", out _cmbAnimal2, out _cmbWeapon2);
        var slot3Card = CreateSlotCard(3, "💚 Slot 3: Support (Hỗ trợ)", out _cmbAnimal3, out _cmbWeapon3);

        mainStack.Controls.Add(slot1Card);
        mainStack.Controls.Add(slot2Card);
        mainStack.Controls.Add(slot3Card);

        // 5. Deploy & Clear Team Row
        var deployRow = new FlowLayoutPanel
        {
            Width = 320,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 4, 0, 8)
        };

        _btnDeployTeam = new Button
        {
            Text = "🚀 Trang bị Team",
            Width = 214,
            Height = 38,
            Margin = new Padding(0, 0, 6, 0),
            Cursor = Cursors.Hand
        };
        DarkTheme.ApplyButtonStyle(_btnDeployTeam, isPrimary: true);
        _btnDeployTeam.Click += async (s, e) => await OnDeployTeamClick();

        _btnClearTeam = new Button
        {
            Text = "🗑️ Gỡ Team cũ",
            Width = 100,
            Height = 38,
            Margin = new Padding(0),
            Font = DarkTheme.SmallButtonFont,
            Cursor = Cursors.Hand
        };
        ApplyClearButtonStyle(_btnClearTeam);
        _btnClearTeam.Click += async (s, e) => await OnClearTeamClick();

        deployRow.Controls.Add(_btnDeployTeam);
        deployRow.Controls.Add(_btnClearTeam);
        mainStack.Controls.Add(deployRow);

        Controls.Add(mainStack);
    }

    private Control CreateInspectionRow()
    {
        var panel = new FlowLayoutPanel
        {
            Width = 320,
            Height = 34,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 6)
        };

        const int btnW = 100;
        const int btnH = 30;

        _btnViewTeam = new Button { Text = "Xem Team", Size = new Size(btnW, btnH), Margin = new Padding(0, 0, 6, 0) };
        _btnWeapons = new Button { Text = "Kho Vũ Khí", Size = new Size(btnW, btnH), Margin = new Padding(0, 0, 6, 0) };
        _btnZoo = new Button { Text = "Kho Thú", Size = new Size(btnW, btnH), Margin = new Padding(0) };

        DarkTheme.ApplyButtonStyle(_btnViewTeam, isPrimary: false);
        DarkTheme.ApplyButtonStyle(_btnWeapons, isPrimary: false);
        DarkTheme.ApplyButtonStyle(_btnZoo, isPrimary: false);

        var viewItem = new CommandItem { Id = "team_view", Label = "Xem Team", CommandText = "owo team", CooldownSeconds = 5 };
        var weaponItem = new CommandItem { Id = "team_weapons", Label = "Kho Vũ Khí", CommandText = "owow", CooldownSeconds = 5 };
        var zooItem = new CommandItem { Id = "team_zoo", Label = "Kho Thú", CommandText = "owozoo", CooldownSeconds = 5 };

        _cooldownManager.RegisterButton(_btnViewTeam, viewItem);
        _cooldownManager.RegisterButton(_btnWeapons, weaponItem);
        _cooldownManager.RegisterButton(_btnZoo, zooItem);

        _btnViewTeam.Click += async (s, e) => await DispatchQuickCheck(viewItem);
        _btnWeapons.Click += async (s, e) => await DispatchQuickCheck(weaponItem);
        _btnZoo.Click += async (s, e) => await DispatchQuickCheck(zooItem);

        panel.Controls.Add(_btnViewTeam);
        panel.Controls.Add(_btnWeapons);
        panel.Controls.Add(_btnZoo);

        return panel;
    }

    private Control CreateSyncActionRow()
    {
        var panel = new FlowLayoutPanel
        {
            Width = 320,
            Height = 32,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 8)
        };

        _btnManualSync = new Button
        {
            Text = "📥 Đồng bộ Clipboard",
            Width = 224,
            Height = 28,
            Margin = new Padding(0, 0, 6, 0),
            Font = DarkTheme.SmallButtonFont,
            Cursor = Cursors.Hand
        };
        DarkTheme.ApplyButtonStyle(_btnManualSync, isPrimary: false);
        _btnManualSync.Click += OnManualSyncClick;

        _btnClearInventory = new Button
        {
            Text = "🗑️ Xóa Kho",
            Width = 90,
            Height = 28,
            Margin = new Padding(0),
            Font = DarkTheme.SmallButtonFont,
            Cursor = Cursors.Hand
        };
        ApplyClearButtonStyle(_btnClearInventory);
        _btnClearInventory.Click += OnClearInventoryClick;

        panel.Controls.Add(_btnManualSync);
        panel.Controls.Add(_btnClearInventory);

        return panel;
    }

    private static void ApplyClearButtonStyle(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = Color.FromArgb(43, 45, 49); // #2B2D31
        btn.ForeColor = Color.FromArgb(218, 55, 60); // Danger red text
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(56, 58, 64);
        btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 31, 34);
    }

    private void OnClearInventoryClick(object? sender, EventArgs e)
    {
        var confirm = MessageBox.Show(
            "Bạn có chắc chắn muốn xóa toàn bộ dữ liệu kho vũ khí và vật phẩm không?\n(Thao tác này giúp bạn làm mới kho đồ từ đầu)",
            "Xác nhận xóa kho",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm == DialogResult.Yes)
        {
            InventoryService.Instance.ClearInventory();
            _onStatusUpdate("🗑️ Đã xóa toàn bộ kho đồ thành công!", false);
        }
    }

    private Control CreatePresetRow()
    {
        var panel = new Panel
        {
            Width = 320,
            Height = 30,
            Margin = new Padding(0, 0, 0, 8)
        };

        var lblPreset = new Label
        {
            Text = "Đội hình:",
            Font = DarkTheme.SmallButtonFont,
            ForeColor = DarkTheme.TextMuted,
            Location = new Point(0, 5),
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _cmbPresets = new ComboBox
        {
            Location = new Point(68, 2),
            Size = new Size(146, 24),
            DropDownWidth = 260,
            DropDownStyle = ComboBoxStyle.DropDown,
            BackColor = DarkTheme.InputBackground,
            ForeColor = DarkTheme.InputText,
            Font = DarkTheme.InputFont,
            FlatStyle = FlatStyle.Flat
        };
        AttachFocusActivation(_cmbPresets);
        _cmbPresets.SelectedIndexChanged += OnPresetSelected;

        _btnSavePreset = new Button
        {
            Text = "Lưu Preset",
            Location = new Point(220, 1),
            Size = new Size(100, 26),
            Cursor = Cursors.Hand
        };
        DarkTheme.ApplyButtonStyle(_btnSavePreset, isPrimary: false);
        _btnSavePreset.Click += OnSavePresetClick;

        panel.Controls.Add(lblPreset);
        panel.Controls.Add(_cmbPresets);
        panel.Controls.Add(_btnSavePreset);

        return panel;
    }

    private Control CreateSlotCard(int slotNumber, string roleTitle, out ComboBox cmbAnimal, out ComboBox cmbWeapon)
    {
        var card = new Panel
        {
            Width = 320,
            Height = 72,
            BackColor = DarkTheme.GroupBackground,
            Margin = new Padding(0, 0, 0, 8)
        };

        var titleLabel = new Label
        {
            Text = roleTitle,
            Font = DarkTheme.GroupHeaderFont,
            ForeColor = DarkTheme.TextHeader,
            Location = new Point(8, 6),
            Size = new Size(276, 20),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var btnQuickRemove = new Button
        {
            Text = "✕",
            Location = new Point(288, 4),
            Size = new Size(24, 22),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Color.FromArgb(218, 55, 60), // #DA373C Danger Red
            BackColor = Color.FromArgb(43, 45, 49),  // #2B2D31 Dark Accent
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnQuickRemove.FlatAppearance.BorderSize = 0;
        btnQuickRemove.FlatAppearance.MouseOverBackColor = Color.FromArgb(56, 58, 64);
        btnQuickRemove.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 31, 34);

        var lblAnimal = new Label
        {
            Text = "Tên thú:",
            Font = DarkTheme.SmallButtonFont,
            ForeColor = DarkTheme.TextMuted,
            Location = new Point(8, 34),
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        cmbAnimal = new ComboBox
        {
            Location = new Point(66, 32),
            Size = new Size(90, 24),
            DropDownWidth = 220,
            DropDownStyle = ComboBoxStyle.DropDown,
            BackColor = DarkTheme.InputBackground,
            ForeColor = DarkTheme.InputText,
            Font = DarkTheme.InputFont,
            FlatStyle = FlatStyle.Flat
        };
        AttachFocusActivation(cmbAnimal);

        var lblWeapon = new Label
        {
            Text = "Vũ khí:",
            Font = DarkTheme.SmallButtonFont,
            ForeColor = DarkTheme.TextMuted,
            Location = new Point(160, 34),
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        cmbWeapon = new ComboBox
        {
            Location = new Point(212, 32),
            Size = new Size(100, 24),
            DropDownWidth = 320,
            DropDownStyle = ComboBoxStyle.DropDown,
            BackColor = DarkTheme.InputBackground,
            ForeColor = DarkTheme.InputText,
            Font = DarkTheme.InputFont,
            FlatStyle = FlatStyle.Flat
        };
        AttachFocusActivation(cmbWeapon);

        var slotAnimalRef = cmbAnimal;
        var slotWeaponRef = cmbWeapon;

        btnQuickRemove.Click += (s, e) =>
        {
            string animalName = TeamService.SanitizeAnimalName(slotAnimalRef.Text);
            if (string.IsNullOrWhiteSpace(animalName))
            {
                var currentActive = InventoryService.Instance.GetActiveTeam();
                var activeSlot = slotNumber switch
                {
                    1 => currentActive?.Slot1,
                    2 => currentActive?.Slot2,
                    3 => currentActive?.Slot3,
                    _ => null
                };
                if (!string.IsNullOrWhiteSpace(activeSlot?.AnimalName))
                {
                    animalName = TeamService.SanitizeAnimalName(activeSlot.AnimalName);
                }
            }

            if (string.IsNullOrWhiteSpace(animalName))
            {
                _onStatusUpdate($"⚠️ Slot {slotNumber} hiện không có thú nuôi nào để gỡ!", true);
                return;
            }

            var status = DiscordService.CheckDiscordStatus();
            if (!status.IsAvailable)
            {
                _onStatusUpdate("🔴 Không tìm thấy Discord! Hãy mở Discord.", true);
                return;
            }

            _onStatusUpdate($"⏳ Đang gửi lệnh gỡ thú Slot {slotNumber}: {animalName}...", false);
            bool sent = InputService.SendCommandToDiscord($"owo team remove {animalName}", status.WindowHandle);

            if (sent)
            {
                slotAnimalRef.Text = string.Empty;
                slotWeaponRef.Text = string.Empty;
                InventoryService.Instance.ClearActiveTeamSlot(slotNumber);
                _onStatusUpdate($"🟢 Đã gửi lệnh gỡ '{animalName}' khỏi Slot {slotNumber}!", false);
            }
            else
            {
                _onStatusUpdate($"🔴 Gửi lệnh gỡ thú Slot {slotNumber} thất bại! Hãy kiểm tra cửa sổ Discord.", true);
            }
        };

        card.Controls.Add(titleLabel);
        card.Controls.Add(btnQuickRemove);
        card.Controls.Add(lblAnimal);
        card.Controls.Add(cmbAnimal);
        card.Controls.Add(lblWeapon);
        card.Controls.Add(cmbWeapon);

        return card;
    }

    private void AttachFocusActivation(Control ctrl)
    {
        // Standard WinForms focus handling
    }

    private void OnInventoryChanged()
    {
        if (InvokeRequired)
        {
            BeginInvoke(new Action(ReloadInventoryDropdowns));
        }
        else
        {
            ReloadInventoryDropdowns();
        }
    }

    /// <summary>
    /// Loads pet names and weapons (sorted by tier and quality) from inventory into ComboBoxes (FR-009, FR-010).
    /// </summary>
    public void ReloadInventoryDropdowns()
    {
        var pets = InventoryService.Instance.GetPets();
        var weapons = InventoryService.Instance.GetWeapons();

        UpdateComboItems(_cmbAnimal1, pets.Select(p => p.Name).ToList(), 220);
        UpdateComboItems(_cmbAnimal2, pets.Select(p => p.Name).ToList(), 220);
        UpdateComboItems(_cmbAnimal3, pets.Select(p => p.Name).ToList(), 220);

        UpdateComboItems(_cmbWeapon1, weapons.Select(w => w.DisplayText).ToList(), 320);
        UpdateComboItems(_cmbWeapon2, weapons.Select(w => w.DisplayText).ToList(), 320);
        UpdateComboItems(_cmbWeapon3, weapons.Select(w => w.DisplayText).ToList(), 320);
    }

    private static void UpdateComboItems(ComboBox cmb, List<string> items, int defaultMinWidth = 220)
    {
        string currentText = cmb.Text;
        cmb.BeginUpdate();
        cmb.Items.Clear();
        int maxWidth = defaultMinWidth;
        foreach (var item in items)
        {
            cmb.Items.Add(item);
            int itemWidth = TextRenderer.MeasureText(item, cmb.Font).Width + SystemInformation.VerticalScrollBarWidth + 16;
            if (itemWidth > maxWidth)
            {
                maxWidth = itemWidth;
            }
        }
        cmb.DropDownWidth = Math.Max(cmb.DropDownWidth, maxWidth);
        cmb.Text = currentText; // Preserve currently entered text
        cmb.EndUpdate();
    }

    private void OnManualSyncClick(object? sender, EventArgs e)
    {
        var result = InventoryService.Instance.ParseAndSyncClipboard();
        _onStatusUpdate(result.Message, !result.Success);
    }

    private void LoadPresets()
    {
        _teamConfig = TeamService.LoadTeamConfig();
        _cmbPresets.Items.Clear();

        foreach (var preset in _teamConfig.Presets)
        {
            _cmbPresets.Items.Add(preset);
        }

        if (_cmbPresets.Items.Count > 0)
        {
            int index = _teamConfig.Presets.FindIndex(p => p.Id == _teamConfig.ActivePresetId);
            _cmbPresets.SelectedIndex = index >= 0 ? index : 0;
        }
    }

    private void OnPresetSelected(object? sender, EventArgs e)
    {
        if (_cmbPresets.SelectedItem is TeamPreset selected)
        {
            PopulateSlotsFromPreset(selected);
            _teamConfig.ActivePresetId = selected.Id;
            TeamService.SaveTeamConfig(_teamConfig);
            _onStatusUpdate($"🟢 Đã chọn preset: {selected.Name}", false);
        }
    }

    private void PopulateSlotsFromPreset(TeamPreset preset)
    {
        var s1 = preset.Slots.FirstOrDefault(s => s.SlotNumber == 1);
        var s2 = preset.Slots.FirstOrDefault(s => s.SlotNumber == 2);
        var s3 = preset.Slots.FirstOrDefault(s => s.SlotNumber == 3);

        _cmbAnimal1.Text = s1?.AnimalName ?? string.Empty;
        SetWeaponComboValue(_cmbWeapon1, s1?.WeaponId);

        _cmbAnimal2.Text = s2?.AnimalName ?? string.Empty;
        SetWeaponComboValue(_cmbWeapon2, s2?.WeaponId);

        _cmbAnimal3.Text = s3?.AnimalName ?? string.Empty;
        SetWeaponComboValue(_cmbWeapon3, s3?.WeaponId);
    }

    private void OnActiveTeamSynced(ActiveTeamConfig team)
    {
        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => PopulateSlotsFromActiveTeam(team)));
        }
        else
        {
            PopulateSlotsFromActiveTeam(team);
        }
    }

    private void PopulateSlotsFromActiveTeam(ActiveTeamConfig team)
    {
        if (team.Slot1 != null)
        {
            _cmbAnimal1.Text = team.Slot1.AnimalName ?? string.Empty;
            SetWeaponComboValue(_cmbWeapon1, team.Slot1.WeaponId);
        }
        if (team.Slot2 != null)
        {
            _cmbAnimal2.Text = team.Slot2.AnimalName ?? string.Empty;
            SetWeaponComboValue(_cmbWeapon2, team.Slot2.WeaponId);
        }
        if (team.Slot3 != null)
        {
            _cmbAnimal3.Text = team.Slot3.AnimalName ?? string.Empty;
            SetWeaponComboValue(_cmbWeapon3, team.Slot3.WeaponId);
        }

        _onStatusUpdate("📥 Đã tự động điền đội hình hiện tại vào 3 Slot!", false);
    }

    /// <summary>
    /// Locally populates the target battle slot's weapon ComboBox from Weapon Manager (FR-020).
    /// Does not dispatch any Discord command; user reviews, saves presets, or deploys from Team Manager.
    /// </summary>
    public void AssignWeaponToSlot(int slotNumber, string weaponId)
    {
        if (string.IsNullOrWhiteSpace(weaponId)) return;

        ComboBox? targetCombo = slotNumber switch
        {
            1 => _cmbWeapon1,
            2 => _cmbWeapon2,
            3 => _cmbWeapon3,
            _ => null
        };

        if (targetCombo == null) return;

        SetWeaponComboValue(targetCombo, weaponId);
    }

    private static void SetWeaponComboValue(ComboBox cmb, string? weaponId)
    {
        if (string.IsNullOrWhiteSpace(weaponId))
        {
            cmb.Text = string.Empty;
            return;
        }

        string cleanId = TeamService.SanitizeWeaponId(weaponId);
        foreach (var item in cmb.Items)
        {
            if (item is string str && TeamService.SanitizeWeaponId(str).Equals(cleanId, StringComparison.OrdinalIgnoreCase))
            {
                cmb.SelectedItem = item;
                return;
            }
        }
        cmb.Text = weaponId;
    }

    private void OnSavePresetClick(object? sender, EventArgs e)
    {
        string presetName = _cmbPresets.Text.Trim();
        if (string.IsNullOrWhiteSpace(presetName))
        {
            _onStatusUpdate("⚠️ Vui lòng nhập tên Đội hình cần lưu!", true);
            return;
        }

        var existing = _teamConfig.Presets.FirstOrDefault(p => p.Name.Equals(presetName, StringComparison.OrdinalIgnoreCase));
        if (existing == null)
        {
            existing = new TeamPreset { Id = Guid.NewGuid().ToString("N"), Name = presetName };
            _teamConfig.Presets.Add(existing);
        }

        existing.Slots = new List<TeamSlot>
        {
            new() { SlotNumber = 1, Role = "Tanker", AnimalName = _cmbAnimal1.Text.Trim(), WeaponId = _cmbWeapon1.Text.Trim() },
            new() { SlotNumber = 2, Role = "Damage", AnimalName = _cmbAnimal2.Text.Trim(), WeaponId = _cmbWeapon2.Text.Trim() },
            new() { SlotNumber = 3, Role = "Support", AnimalName = _cmbAnimal3.Text.Trim(), WeaponId = _cmbWeapon3.Text.Trim() }
        };

        _teamConfig.ActivePresetId = existing.Id;
        TeamService.SaveTeamConfig(_teamConfig);

        LoadPresets();
        _onStatusUpdate($"🟢 Đã lưu preset '{presetName}' thành công!", false);
    }

    /// <summary>
    /// Returns the currently configured pet names from active slots for battle count tracking (FR-012).
    /// </summary>
    public List<string> GetActiveTeamPetNames()
    {
        var pets = new List<string>();
        if (!string.IsNullOrWhiteSpace(_cmbAnimal1.Text)) pets.Add(_cmbAnimal1.Text.Trim());
        if (!string.IsNullOrWhiteSpace(_cmbAnimal2.Text)) pets.Add(_cmbAnimal2.Text.Trim());
        if (!string.IsNullOrWhiteSpace(_cmbAnimal3.Text)) pets.Add(_cmbAnimal3.Text.Trim());
        return pets;
    }

    private async Task OnDeployTeamClick()
    {
        var status = DiscordService.CheckDiscordStatus();
        if (!status.IsAvailable)
        {
            _onStatusUpdate("🔴 Không tìm thấy Discord! Hãy mở Discord.", true);
            return;
        }

        var currentSlots = new List<TeamSlot>
        {
            new() { SlotNumber = 1, Role = "Tanker", AnimalName = _cmbAnimal1.Text, WeaponId = _cmbWeapon1.Text },
            new() { SlotNumber = 2, Role = "Damage", AnimalName = _cmbAnimal2.Text, WeaponId = _cmbWeapon2.Text },
            new() { SlotNumber = 3, Role = "Support", AnimalName = _cmbAnimal3.Text, WeaponId = _cmbWeapon3.Text }
        };

        var queue = TeamService.BuildDeploymentQueue(currentSlots);
        if (queue.Count == 0)
        {
            _onStatusUpdate("⚠️ Vui lòng nhập ít nhất tên của 1 thú nuôi!", true);
            return;
        }

        _btnDeployTeam.Enabled = false;
        _btnClearTeam.Enabled = false;
        DarkTheme.ApplyButtonStyle(_btnDeployTeam, isPrimary: true, isCooldown: true);

        _activeDeployCts = new CancellationTokenSource();

        try
        {
            bool success = await TeamService.ExecuteDeploymentAsync(
                queue,
                status.WindowHandle,
                (curr, total, desc) =>
                {
                    _btnDeployTeam.Text = $"Đang trang bị ({curr}/{total})...";
                    _onStatusUpdate($"⏳ {desc} ({curr}/{total})", false);
                },
                _activeDeployCts.Token
            );

            if (success)
            {
                _onStatusUpdate("🟢 Đã trang bị toàn bộ Team thành công!", false);
            }
            else
            {
                _onStatusUpdate("🔴 Thao tác trang bị Team bị gián đoạn.", true);
            }
        }
        catch (OperationCanceledException)
        {
            _onStatusUpdate("🟢 Đã hủy quá trình trang bị Team.", false);
        }
        finally
        {
            _btnDeployTeam.Enabled = true;
            _btnClearTeam.Enabled = true;
            DarkTheme.ApplyButtonStyle(_btnDeployTeam, isPrimary: true, isCooldown: false);
            _btnDeployTeam.Text = "🚀 Trang bị Team";
            _activeDeployCts = null;
        }
    }

    private async Task OnClearTeamClick()
    {
        var status = DiscordService.CheckDiscordStatus();
        if (!status.IsAvailable)
        {
            _onStatusUpdate("🔴 Không tìm thấy Discord! Hãy mở Discord.", true);
            return;
        }

        var currentSlots = new List<TeamSlot>
        {
            new() { SlotNumber = 1, Role = "Tanker", AnimalName = _cmbAnimal1.Text, WeaponId = _cmbWeapon1.Text },
            new() { SlotNumber = 2, Role = "Damage", AnimalName = _cmbAnimal2.Text, WeaponId = _cmbWeapon2.Text },
            new() { SlotNumber = 3, Role = "Support", AnimalName = _cmbAnimal3.Text, WeaponId = _cmbWeapon3.Text }
        };

        var activeTeam = InventoryService.Instance.GetActiveTeam();
        var queue = TeamService.BuildClearTeamQueue(currentSlots, activeTeam);
        if (queue.Count == 0)
        {
            _onStatusUpdate("⚠️ Không có thú nuôi nào trong đội hình để gỡ!", true);
            return;
        }

        _btnDeployTeam.Enabled = false;
        _btnClearTeam.Enabled = false;
        DarkTheme.ApplyButtonStyle(_btnDeployTeam, isPrimary: true, isCooldown: true);

        _activeDeployCts = new CancellationTokenSource();

        try
        {
            bool success = await TeamService.ExecuteDeploymentAsync(
                queue,
                status.WindowHandle,
                (curr, total, desc) =>
                {
                    _btnClearTeam.Text = $"Gỡ ({curr}/{total})...";
                    _onStatusUpdate($"⏳ {desc} ({curr}/{total})", false);
                },
                _activeDeployCts.Token
            );

            if (success)
            {
                _cmbAnimal1.Text = string.Empty;
                _cmbWeapon1.Text = string.Empty;
                _cmbAnimal2.Text = string.Empty;
                _cmbWeapon2.Text = string.Empty;
                _cmbAnimal3.Text = string.Empty;
                _cmbWeapon3.Text = string.Empty;
                InventoryService.Instance.SetActiveTeam(null);
                _onStatusUpdate("🟢 Đã gỡ toàn bộ thú khỏi Team thành công!", false);
            }
            else
            {
                _onStatusUpdate("🔴 Thao tác gỡ Team bị gián đoạn.", true);
            }
        }
        catch (OperationCanceledException)
        {
            _onStatusUpdate("🟢 Đã hủy quá trình gỡ Team.", false);
        }
        finally
        {
            _btnDeployTeam.Enabled = true;
            _btnClearTeam.Enabled = true;
            DarkTheme.ApplyButtonStyle(_btnDeployTeam, isPrimary: true, isCooldown: false);
            _btnClearTeam.Text = "🗑️ Gỡ Team cũ";
            _activeDeployCts = null;
        }
    }

    private async Task DispatchQuickCheck(CommandItem cmd)
    {
        var status = DiscordService.CheckDiscordStatus();
        if (!status.IsAvailable)
        {
            _onStatusUpdate("🔴 Không tìm thấy Discord! Hãy mở Discord.", true);
            return;
        }

        _onStatusUpdate($"⏳ Đang gửi {cmd.Label}...", false);

        await _cooldownManager.TriggerCommandAsync(cmd.Id, async (token) =>
        {
            bool sent = InputService.SendCommandToDiscord(cmd.CommandText ?? string.Empty, status.WindowHandle);
            if (sent)
            {
                // Status bar hint for read-only inspection commands (FR-014, US6)
                _onStatusUpdate($"🟢 Đã gửi {cmd.Label}! 💡 Mẹo: Nhấn Ctrl+C kết quả trên Discord để đồng bộ kho.", false);
            }
            return sent;
        });
    }

    public void CancelActiveDeployment()
    {
        try
        {
            _activeDeployCts?.Cancel();
        }
        catch
        {
        }
    }
}
