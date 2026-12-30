using System.Drawing;
using System.Windows.Forms;
using OwOStreamDeck.Models;
using OwOStreamDeck.Services;

namespace OwOStreamDeck.UI;

public class WeaponManagerControl : UserControl
{
    private readonly CooldownManager _cooldownManager;
    private readonly Action<string, bool> _onStatusUpdate;
    private readonly string _discordProcessName;

    private NonJumpingPanel _scrollPanel = null!;
    private FlowLayoutPanel _bodyFlow = null!;
    private FlowLayoutPanel _weaponListFlow = null!;

    private CommandButton _btnOpenWeapons = null!;
    private CommandButton _btnSyncClipboard = null!;
    private CommandButton _btnClearWeapons = null!;

    private TextBox _txtSearch = null!;
    private ComboBox _cmbRarity = null!;
    private ComboBox _cmbQuality = null!;
    private ComboBox _cmbSort = null!;
    private Label _lblCount = null!;
    private DateTime _lastRerollUtc = DateTime.MinValue;

    public event Action<int, string>? WeaponAssignedToSlot;

    public WeaponManagerControl(
        CooldownManager cooldownManager,
        Action<string, bool> onStatusUpdate,
        string discordProcessName = "Discord")
    {
        _cooldownManager = cooldownManager;
        _onStatusUpdate = onStatusUpdate;
        _discordProcessName = discordProcessName;

        InitializeControlProperties();
        BuildUI();

        InventoryService.Instance.InventoryChanged += OnInventoryOrTeamUpdated;
        InventoryService.Instance.ActiveTeamSynced += OnActiveTeamSynced;

        RefreshWeaponList();
    }

    private void InitializeControlProperties()
    {
        Dock = DockStyle.Fill;
        AutoScroll = false;
        BackColor = DarkTheme.WindowBackground;
        Padding = new Padding(0);
    }

    private void BuildUI()
    {
        _scrollPanel = new NonJumpingPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = DarkTheme.WindowBackground,
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0)
        };

        _bodyFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Width = 324,
            Padding = new Padding(0),
            Margin = new Padding(0),
            BackColor = DarkTheme.WindowBackground
        };

        _bodyFlow.Controls.Add(CreateToolbarCard());
        _bodyFlow.Controls.Add(CreateFilterCard());

        _weaponListFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Width = 320,
            Padding = new Padding(0),
            Margin = new Padding(0),
            BackColor = DarkTheme.WindowBackground
        };
        _bodyFlow.Controls.Add(_weaponListFlow);

        _scrollPanel.Controls.Add(_bodyFlow);
        Controls.Add(_scrollPanel);
    }

    private Panel CreateToolbarCard()
    {
        var card = new Panel
        {
            Width = 320,
            Height = 42,
            BackColor = DarkTheme.GroupBackground,
            Margin = new Padding(0, 0, 0, 8)
        };

        var openWeaponsCmd = new CommandItem
        {
            Id = "wm_open_weapons",
            Label = "⚔️ Kho Vũ Khí",
            CommandText = "owow",
            CooldownSeconds = 5,
            IsPrimary = false
        };

        _btnOpenWeapons = new CommandButton
        {
            Text = openWeaponsCmd.Label,
            Location = new Point(8, 6),
            Size = new Size(122, 30)
        };
        DarkTheme.ApplyButtonStyle(_btnOpenWeapons, isPrimary: false);
        _btnOpenWeapons.Font = DarkTheme.SmallButtonFont;
        _cooldownManager.RegisterButton(_btnOpenWeapons, openWeaponsCmd);
        _btnOpenWeapons.Click += async (s, e) => await DispatchOpenWeaponsAsync(openWeaponsCmd);

        _btnSyncClipboard = new CommandButton
        {
            Text = "📋 Đồng bộ",
            Location = new Point(136, 6),
            Size = new Size(134, 30)
        };
        DarkTheme.ApplyButtonStyle(_btnSyncClipboard, isPrimary: true);
        _btnSyncClipboard.Font = DarkTheme.SmallButtonFont;
        _btnSyncClipboard.Click += (s, e) =>
        {
            var result = InventoryService.Instance.ParseAndSyncClipboard();
            _onStatusUpdate(result.Message, !result.Success);
        };

        _btnClearWeapons = new CommandButton
        {
            Text = "🗑️",
            Location = new Point(276, 6),
            Size = new Size(36, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = DarkTheme.DangerButton,
            ForeColor = DarkTheme.TextPrimary,
            Font = DarkTheme.SmallButtonFont,
            Cursor = Cursors.Hand
        };
        _btnClearWeapons.FlatAppearance.BorderSize = 0;
        _btnClearWeapons.FlatAppearance.MouseOverBackColor = DarkTheme.DangerButtonHover;
        _btnClearWeapons.Click += OnClearWeaponsOnlyClick;

        card.Controls.Add(_btnOpenWeapons);
        card.Controls.Add(_btnSyncClipboard);
        card.Controls.Add(_btnClearWeapons);

        return card;
    }

    private Panel CreateFilterCard()
    {
        var card = new Panel
        {
            Width = 320,
            Height = 100,
            BackColor = DarkTheme.GroupBackground,
            Margin = new Padding(0, 0, 0, 8)
        };

        _txtSearch = new TextBox
        {
            Location = new Point(8, 8),
            Size = new Size(304, 24),
            PlaceholderText = "🔍 Tìm theo tên hoặc ID..."
        };
        DarkTheme.ApplyInputStyle(_txtSearch);
        _txtSearch.TextChanged += (s, e) => RefreshWeaponList();

        _cmbRarity = CreateDarkComboBox(new Point(8, 38), new Size(149, 24));
        _cmbRarity.Items.AddRange(new object[]
        {
            "Tất cả độ hiếm",
            "Fabled",
            "Legendary",
            "Mythic",
            "Epic",
            "Rare",
            "Uncommon",
            "Common"
        });
        _cmbRarity.SelectedIndex = 0;
        _cmbRarity.SelectedIndexChanged += (s, e) => RefreshWeaponList();

        _cmbQuality = CreateDarkComboBox(new Point(163, 38), new Size(149, 24));
        _cmbQuality.Items.AddRange(new object[]
        {
            "Chất lượng: Tất cả",
            "≥ 50%",
            "≥ 75%",
            "≥ 90%"
        });
        _cmbQuality.SelectedIndex = 0;
        _cmbQuality.SelectedIndexChanged += (s, e) => RefreshWeaponList();

        _cmbSort = CreateDarkComboBox(new Point(8, 68), new Size(186, 24));
        _cmbSort.Items.AddRange(new object[]
        {
            "Sắp xếp: Độ hiếm ↓",
            "Sắp xếp: Chất lượng ↓",
            "Sắp xếp: Tên A-Z",
            "Sắp xếp: ID A-Z"
        });
        _cmbSort.SelectedIndex = 0;
        _cmbSort.SelectedIndexChanged += (s, e) => RefreshWeaponList();

        _lblCount = new Label
        {
            Text = "0 / 0 vũ khí",
            Font = DarkTheme.StatusFont,
            ForeColor = DarkTheme.TextMuted,
            Location = new Point(198, 68),
            Size = new Size(114, 24),
            TextAlign = ContentAlignment.MiddleRight
        };

        card.Controls.Add(_txtSearch);
        card.Controls.Add(_cmbRarity);
        card.Controls.Add(_cmbQuality);
        card.Controls.Add(_cmbSort);
        card.Controls.Add(_lblCount);

        return card;
    }

    private static ComboBox CreateDarkComboBox(Point location, Size size)
    {
        return new ComboBox
        {
            Location = location,
            Size = size,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = DarkTheme.InputBackground,
            ForeColor = DarkTheme.InputText,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular)
        };
    }

    private async Task DispatchOpenWeaponsAsync(CommandItem cmd)
    {
        var status = DiscordService.CheckDiscordStatus(_discordProcessName);
        if (!status.IsAvailable)
        {
            _onStatusUpdate("🔴 Không tìm thấy Discord! Hãy mở Discord.", true);
            return;
        }

        _onStatusUpdate($"⏳ Đang gửi {cmd.CommandText}...", false);

        await _cooldownManager.TriggerCommandAsync(cmd.Id, _ =>
        {
            bool sent = InputService.SendCommandToDiscord(cmd.CommandText ?? "owow", status.WindowHandle);
            if (sent)
            {
                _onStatusUpdate("🟢 Đã gửi owow! 💡 Mẹo: Copy kết quả trên Discord để cập nhật Kho Vũ Khí.", false);
            }
            else
            {
                _onStatusUpdate("🔴 Gửi lệnh owow thất bại.", true);
            }
            return Task.FromResult(sent);
        });
    }

    private void OnClearWeaponsOnlyClick(object? sender, EventArgs e)
    {
        var weapons = InventoryService.Instance.GetWeapons();
        if (weapons.Count == 0)
        {
            _onStatusUpdate("ℹ️ Kho vũ khí hiện đang trống.", false);
            return;
        }

        var confirm = MessageBox.Show(
            $"Xóa toàn bộ {weapons.Count} vũ khí đã lưu?\n(Kho thú, lượt xuất trận, vật phẩm và đội hình hiện tại sẽ được giữ nguyên.)",
            "Xác nhận xóa Kho Vũ Khí",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm == DialogResult.Yes)
        {
            int removed = InventoryService.Instance.ClearWeaponsOnly();
            _onStatusUpdate($"🗑️ Đã xóa {removed} vũ khí (đã giữ nguyên thú và vật phẩm).", false);
        }
    }

    private void OnActiveTeamSynced(ActiveTeamConfig _) => OnInventoryOrTeamUpdated();

    private void OnInventoryOrTeamUpdated()
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(RefreshWeaponList);
            }
            catch (ObjectDisposedException)
            {
            }
        }
        else
        {
            RefreshWeaponList();
        }
    }

    public void RefreshWeaponList()
    {
        if (IsDisposed) return;

        var allWeapons = InventoryService.Instance.GetWeapons();
        var equippedMap = InventoryService.Instance.GetEquippedWeaponMap();

        string query = _txtSearch.Text.Trim();
        string? selectedRarity = _cmbRarity.SelectedIndex > 0 ? _cmbRarity.SelectedItem?.ToString() : null;
        double minQuality = _cmbQuality.SelectedIndex switch
        {
            1 => 50,
            2 => 75,
            3 => 90,
            _ => 0
        };

        IEnumerable<WeaponItem> filtered = allWeapons;

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(w =>
                w.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                w.Id.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(selectedRarity))
        {
            filtered = filtered.Where(w =>
                string.Equals(w.Rarity, selectedRarity, StringComparison.OrdinalIgnoreCase));
        }

        if (minQuality > 0)
        {
            filtered = filtered.Where(w => w.QualityValue >= minQuality);
        }

        filtered = _cmbSort.SelectedIndex switch
        {
            1 => filtered.OrderByDescending(w => w.QualityValue).ThenByDescending(w => w.RarityRank).ThenBy(w => w.Name),
            2 => filtered.OrderBy(w => w.Name, StringComparer.OrdinalIgnoreCase).ThenByDescending(w => w.QualityValue),
            3 => filtered.OrderBy(w => w.Id, StringComparer.OrdinalIgnoreCase),
            _ => filtered.OrderByDescending(w => w.RarityRank).ThenByDescending(w => w.QualityValue).ThenBy(w => w.Name)
        };

        var resultList = filtered.ToList();
        _lblCount.Text = $"{resultList.Count} / {allWeapons.Count} vũ khí";

        _weaponListFlow.SuspendLayout();
        try
        {
            foreach (Control c in _weaponListFlow.Controls)
            {
                c.Dispose();
            }
            _weaponListFlow.Controls.Clear();

            if (allWeapons.Count == 0)
            {
                _weaponListFlow.Controls.Add(CreateEmptyStatePanel(
                    "⚔️ Chưa có vũ khí nào trong kho.\nBấm \"⚔️ Kho Vũ Khí\" (owow), copy kết quả từ Discord rồi bấm \"📋 Đồng bộ\" (hoặc bật 📋 tự động ở thanh tiêu đề)."));
            }
            else if (resultList.Count == 0)
            {
                _weaponListFlow.Controls.Add(CreateEmptyStatePanel("🔍 Không tìm thấy vũ khí khớp với bộ lọc hiện tại."));
            }
            else
            {
                foreach (var weapon in resultList)
                {
                    equippedMap.TryGetValue(weapon.Id, out string? equippedLabel);
                    _weaponListFlow.Controls.Add(CreateWeaponCard(weapon, equippedLabel));
                }
            }
        }
        finally
        {
            _weaponListFlow.ResumeLayout(true);
        }
    }

    private static Panel CreateEmptyStatePanel(string message)
    {
        var panel = new Panel
        {
            Width = 320,
            Height = 84,
            BackColor = DarkTheme.GroupBackground,
            Margin = new Padding(0, 0, 0, 6)
        };

        var lbl = new Label
        {
            Text = message,
            Font = DarkTheme.StatusFont,
            ForeColor = DarkTheme.TextMuted,
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
            TextAlign = ContentAlignment.MiddleCenter
        };

        panel.Controls.Add(lbl);
        return panel;
    }

    private Panel CreateWeaponCard(WeaponItem weapon, string? equippedLabel)
    {
        var card = new Panel
        {
            Width = 320,
            Height = 108,
            BackColor = DarkTheme.GroupBackground,
            Margin = new Padding(0, 0, 0, 6)
        };

        Color rarityColor = DarkTheme.GetRarityColor(weapon.Rarity);
        string rarityTag = string.IsNullOrWhiteSpace(weapon.Rarity)
            ? "[?]"
            : $"[{weapon.Rarity.ToUpperInvariant()}]";

        var rarityFont = new Font("Segoe UI", 8f, FontStyle.Bold);
        int rarityWidth = TextRenderer.MeasureText(rarityTag, rarityFont).Width;

        var lblRarity = new Label
        {
            Text = rarityTag,
            Font = rarityFont,
            ForeColor = rarityColor,
            Location = new Point(8, 6),
            Size = new Size(rarityWidth, 18),
            TextAlign = ContentAlignment.MiddleLeft
        };
        card.Controls.Add(lblRarity);

        int nameX = 8 + rarityWidth + 4;
        string qualityText = string.IsNullOrWhiteSpace(weapon.Quality) ? "—" : weapon.Quality;

        var lblQuality = new Label
        {
            Text = qualityText,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = weapon.QualityValue >= 90 ? DarkTheme.StatusWarning : DarkTheme.TextHeader,
            Location = new Point(254, 6),
            Size = new Size(58, 18),
            TextAlign = ContentAlignment.MiddleRight
        };
        card.Controls.Add(lblQuality);

        var lblName = new Label
        {
            Text = weapon.Name,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = DarkTheme.TextPrimary,
            Location = new Point(nameX, 6),
            Size = new Size(Math.Max(60, 250 - nameX), 18),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        card.Controls.Add(lblName);

        var lblId = new Label
        {
            Text = $"#{weapon.Id}",
            Font = new Font("Consolas", 8.5f, FontStyle.Bold),
            ForeColor = DarkTheme.TextMuted,
            Location = new Point(8, 25),
            Size = new Size(92, 16),
            TextAlign = ContentAlignment.MiddleLeft
        };
        card.Controls.Add(lblId);

        if (!string.IsNullOrWhiteSpace(equippedLabel))
        {
            var lblEquipped = new Label
            {
                Text = $"🟢 {equippedLabel}",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = DarkTheme.StatusOnline,
                Location = new Point(102, 25),
                Size = new Size(210, 16),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleRight
            };
            card.Controls.Add(lblEquipped);
        }

        string capturedWeaponId = weapon.Id;
        string capturedWeaponName = weapon.Name;

        // Row 3: Team Slot Assignment (flush 8..274) + Delete (278..312), 26px height for crisp Vietnamese diacritics
        for (int slot = 1; slot <= 3; slot++)
        {
            int capturedSlot = slot;
            var btnSlot = new CommandButton
            {
                Text = $"Gán Slot {slot}",
                Location = new Point(8 + ((slot - 1) * 90), 46),
                Size = new Size(86, 26),
                Padding = Padding.Empty,
                TextAlign = ContentAlignment.MiddleCenter
            };
            DarkTheme.ApplyButtonStyle(btnSlot, isPrimary: false);
            btnSlot.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            btnSlot.Click += (s, e) => WeaponAssignedToSlot?.Invoke(capturedSlot, capturedWeaponId);
            card.Controls.Add(btnSlot);
        }

        var btnDelete = new CommandButton
        {
            Text = "✕",
            Location = new Point(278, 46),
            Size = new Size(34, 26),
            Padding = Padding.Empty,
            TextAlign = ContentAlignment.MiddleCenter,
            FlatStyle = FlatStyle.Flat,
            BackColor = DarkTheme.InputBackground,
            ForeColor = DarkTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnDelete.FlatAppearance.BorderSize = 0;
        btnDelete.FlatAppearance.MouseOverBackColor = DarkTheme.DangerButton;
        btnDelete.FlatAppearance.MouseDownBackColor = DarkTheme.DangerButtonHover;
        btnDelete.Click += (s, e) =>
        {
            var confirm = MessageBox.Show(
                $"Xóa vũ khí {capturedWeaponName} (#{capturedWeaponId}) khỏi danh sách đã lưu?",
                "Xác nhận xóa vũ khí",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                if (InventoryService.Instance.RemoveWeapon(capturedWeaponId))
                {
                    _onStatusUpdate($"🗑️ Đã xóa vũ khí #{capturedWeaponId} khỏi kho.", false);
                }
            }
        };
        card.Controls.Add(btnDelete);

        // Row 4: Reroll Stat & Reroll Passive (full-width balanced pair, 26px height)
        var btnRollStat = new CommandButton
        {
            Text = "🎲 Roll Chỉ Số",
            Location = new Point(8, 76),
            Size = new Size(150, 26),
            Padding = Padding.Empty,
            TextAlign = ContentAlignment.MiddleCenter
        };
        DarkTheme.ApplyButtonStyle(btnRollStat, isPrimary: false);
        btnRollStat.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        btnRollStat.Click += (s, e) => DispatchWeaponReroll(capturedWeaponId, "stat", "Roll chỉ số");
        card.Controls.Add(btnRollStat);

        var btnRollPassive = new CommandButton
        {
            Text = "🎲 Roll Nội Tại",
            Location = new Point(162, 76),
            Size = new Size(150, 26),
            Padding = Padding.Empty,
            TextAlign = ContentAlignment.MiddleCenter
        };
        DarkTheme.ApplyButtonStyle(btnRollPassive, isPrimary: false);
        btnRollPassive.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        btnRollPassive.Click += (s, e) => DispatchWeaponReroll(capturedWeaponId, "passive", "Roll nội tại");
        card.Controls.Add(btnRollPassive);

        return card;
    }

    private void DispatchWeaponReroll(string weaponId, string rollType, string displayAction)
    {
        if ((DateTime.UtcNow - _lastRerollUtc).TotalMilliseconds < 1000)
            return;

        var status = DiscordService.CheckDiscordStatus(_discordProcessName);
        if (!status.IsAvailable)
        {
            _onStatusUpdate("🔴 Không tìm thấy Discord! Hãy mở Discord.", true);
            return;
        }

        _lastRerollUtc = DateTime.UtcNow;
        string commandText = $"owo w rr {weaponId} {rollType}";
        bool sent = InputService.SendCommandToDiscord(commandText, status.WindowHandle);
        if (sent)
        {
            _onStatusUpdate($"🎲 Đã gửi {displayAction}: {commandText}", false);
        }
        else
        {
            _onStatusUpdate($"🔴 Gửi lệnh {commandText} thất bại.", true);
        }
    }

    protected override Point ScrollToControl(Control activeControl) => this.AutoScrollPosition;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkTheme.ApplyDarkScrollTheme(Handle);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            InventoryService.Instance.InventoryChanged -= OnInventoryOrTeamUpdated;
            InventoryService.Instance.ActiveTeamSynced -= OnActiveTeamSynced;
        }
        base.Dispose(disposing);
    }
}
