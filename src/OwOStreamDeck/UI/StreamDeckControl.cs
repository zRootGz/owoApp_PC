using System.Drawing;
using System.Windows.Forms;
using OwOStreamDeck.Models;
using OwOStreamDeck.Services;

namespace OwOStreamDeck.UI;

public class StreamDeckControl : UserControl
{
    private readonly CommandConfig _config;
    private readonly CooldownManager _cooldownManager;
    private readonly Action<string, bool> _onStatusUpdate;
    private readonly Func<string, string, Task<SyncActionResult>> _showSyncConfirmation;
    private readonly Dictionary<string, string> _selectedGroupBets = new(StringComparer.OrdinalIgnoreCase);
    private NonJumpingPanel _scrollPanel = null!;
    private FlowLayoutPanel _bodyFlow = null!;
    private Panel _miniContainer = null!;
    private CommandButton _btnMiniCombo = null!;
    private CommandButton _btnMiniPray = null!;

    public event Action? BattleExecuted;

    public StreamDeckControl(
        CommandConfig config,
        CooldownManager cooldownManager,
        Action<string, bool> onStatusUpdate,
        Func<string, string, Task<SyncActionResult>> showSyncConfirmation)
    {
        _config = config;
        _cooldownManager = cooldownManager;
        _onStatusUpdate = onStatusUpdate;
        _showSyncConfirmation = showSyncConfirmation;

        InitializeControlProperties();
        BuildUI();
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
            Width = 330,
            Padding = new Padding(0),
            Margin = new Padding(0),
            BackColor = DarkTheme.WindowBackground
        };

        foreach (var group in _config.Groups)
        {
            var groupCard = CreateGroupCard(group);
            _bodyFlow.Controls.Add(groupCard);
        }

        _scrollPanel.Controls.Add(_bodyFlow);
        Controls.Add(_scrollPanel);

        BuildMiniContainer();
    }

    private void BuildMiniContainer()
    {
        _miniContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = DarkTheme.WindowBackground,
            Visible = false,
            Padding = new Padding(12, 10, 12, 10)
        };

        var comboCmd = _config.Groups.SelectMany(g => g.Commands).FirstOrDefault(c => c.Id == "combo_hb")
            ?? new CommandItem { Id = "combo_hb", Label = "⚡ Combo Hunt+Battle [F1]", IsPrimary = true, CooldownSeconds = 15 };
        var prayCmd = _config.Groups.SelectMany(g => g.Commands).FirstOrDefault(c => c.Id == "pray")
            ?? new CommandItem { Id = "pray", Label = "Pray [F2]", IsPrimary = false, CooldownSeconds = 300 };

        const int miniGap = 8;
        int miniBtnW = (336 - miniGap) / 2; // ~164px

        _btnMiniCombo = new CommandButton
        {
            Text = comboCmd.Label,
            Location = new Point(12, 12),
            Size = new Size(miniBtnW, 40)
        };
        DarkTheme.ApplyButtonStyle(_btnMiniCombo, comboCmd.IsPrimary, isCooldown: false);
        _btnMiniCombo.Click += async (s, e) => await OnCommandButtonClick(comboCmd);
        _cooldownManager.RegisterButton(_btnMiniCombo, comboCmd);
        _miniContainer.Controls.Add(_btnMiniCombo);

        _btnMiniPray = new CommandButton
        {
            Text = prayCmd.Label,
            Location = new Point(12 + miniBtnW + miniGap, 12),
            Size = new Size(miniBtnW, 40)
        };
        DarkTheme.ApplyButtonStyle(_btnMiniPray, prayCmd.IsPrimary, isCooldown: false);
        _btnMiniPray.Click += async (s, e) => await OnCommandButtonClick(prayCmd);
        _cooldownManager.RegisterButton(_btnMiniPray, prayCmd);
        _miniContainer.Controls.Add(_btnMiniPray);

        Controls.Add(_miniContainer);
    }

    public void SetMiniMode(bool isMini)
    {
        if (isMini)
        {
            _scrollPanel.Visible = false;
            _miniContainer.Visible = true;
        }
        else
        {
            _miniContainer.Visible = false;
            _scrollPanel.Visible = true;
        }
    }

    public async Task TriggerCommandById(string commandId)
    {
        if (_cooldownManager.IsInCooldown(commandId))
            return;

        var cmd = _config.Groups.SelectMany(g => g.Commands).FirstOrDefault(c => c.Id == commandId);
        if (cmd != null)
        {
            await OnCommandButtonClick(cmd);
        }
    }

    protected override Point ScrollToControl(Control activeControl) => this.AutoScrollPosition;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkTheme.ApplyDarkScrollTheme(Handle);
    }

    private Control CreateGroupCard(CommandGroup group)
    {
        const int cardWidth = 320;
        int btnHeight = (group.Id == "gems_combo") ? 30 : 34;
        const int gap = 6;
        const int contentX = 8;
        const int contentWidth = cardWidth - (contentX * 2); // 304px

        var card = new Panel
        {
            Width = cardWidth,
            BackColor = DarkTheme.GroupBackground,
            Margin = new Padding(0, 0, 0, 8)
        };

        var titleLabel = new Label
        {
            Text = group.Title,
            Font = DarkTheme.GroupHeaderFont,
            ForeColor = DarkTheme.TextHeader,
            Location = new Point(contentX, 6),
            Size = new Size(contentWidth - 28, 22),
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };
        card.Controls.Add(titleLabel);

        var btnToggle = new Button
        {
            Text = "▼",
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            ForeColor = DarkTheme.TextMuted,
            BackColor = Color.Transparent,
            FlatStyle = FlatStyle.Flat,
            Location = new Point(cardWidth - 28, 6),
            Size = new Size(22, 22),
            Cursor = Cursors.Hand
        };
        btnToggle.FlatAppearance.BorderSize = 0;
        btnToggle.FlatAppearance.MouseOverBackColor = DarkTheme.StandardButtonHover;
        card.Controls.Add(btnToggle);

        int columns = (group.Id == "management" || group.Commands.Count >= 6) ? 3 : 2;

        int currentY = 32;
        int currentX = contentX;
        int colIndex = 0;
        var collapsibleControls = new List<Control>();

        // Render interactive bet denomination selector if group defines bet_amounts (e.g. Minigames)
        if (group.BetAmounts != null && group.BetAmounts.Count > 0)
        {
            string defaultBet = group.BetAmounts.FirstOrDefault(b => b == "1000") ?? group.BetAmounts[0];
            _selectedGroupBets[group.Id] = defaultBet;

            var betHeaderLabel = new Label
            {
                Text = $"💰 Mức cược: {FormatBetLabel(defaultBet)}",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = DarkTheme.TextHeader,
                Location = new Point(contentX, currentY),
                Size = new Size(contentWidth, 18),
                TextAlign = ContentAlignment.MiddleLeft
            };
            card.Controls.Add(betHeaderLabel);
            collapsibleControls.Add(betHeaderLabel);
            currentY += 20;

            const int chipCols = 4;
            const int chipGap = 4;
            const int chipH = 24;
            int chipW = (contentWidth - ((chipCols - 1) * chipGap)) / chipCols; // 73px
            int chipX = contentX;
            int chipCol = 0;
            var betChips = new List<(CommandButton Btn, string Value)>();

            Action refreshBetChips = () =>
            {
                string currentBet = _selectedGroupBets[group.Id];
                bool isAllSelected = currentBet.Equals("all", StringComparison.OrdinalIgnoreCase);
                betHeaderLabel.Text = $"💰 Mức cược: {FormatBetLabel(currentBet)}";
                betHeaderLabel.ForeColor = isAllSelected ? DarkTheme.StatusOffline : DarkTheme.TextHeader;

                foreach (var (chipBtn, val) in betChips)
                {
                    bool isSelected = val.Equals(currentBet, StringComparison.OrdinalIgnoreCase);
                    bool isAllChip = val.Equals("all", StringComparison.OrdinalIgnoreCase);

                    chipBtn.FlatStyle = FlatStyle.Flat;
                    chipBtn.FlatAppearance.BorderSize = 0;

                    if (isSelected && isAllChip)
                    {
                        chipBtn.BackColor = DarkTheme.DangerButton;
                        chipBtn.ForeColor = DarkTheme.TextPrimary;
                        chipBtn.FlatAppearance.MouseOverBackColor = DarkTheme.DangerButtonHover;
                        chipBtn.FlatAppearance.MouseDownBackColor = DarkTheme.DangerButton;
                    }
                    else if (isSelected)
                    {
                        chipBtn.BackColor = DarkTheme.PrimaryButton;
                        chipBtn.ForeColor = DarkTheme.TextPrimary;
                        chipBtn.FlatAppearance.MouseOverBackColor = DarkTheme.PrimaryButtonHover;
                        chipBtn.FlatAppearance.MouseDownBackColor = DarkTheme.PrimaryButton;
                    }
                    else
                    {
                        chipBtn.BackColor = DarkTheme.InputBackground;
                        chipBtn.ForeColor = isAllChip ? DarkTheme.StatusOffline : DarkTheme.TextMuted;
                        chipBtn.FlatAppearance.MouseOverBackColor = DarkTheme.StandardButtonHover;
                        chipBtn.FlatAppearance.MouseDownBackColor = DarkTheme.StandardButton;
                    }
                }
            };

            foreach (var betValue in group.BetAmounts)
            {
                string capturedBet = betValue;
                var chipBtn = new CommandButton
                {
                    Text = FormatBetLabel(capturedBet),
                    Location = new Point(chipX, currentY),
                    Size = new Size(chipW, chipH),
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                chipBtn.Click += (s, e) =>
                {
                    _selectedGroupBets[group.Id] = capturedBet;
                    refreshBetChips();
                    _onStatusUpdate($"🎲 Mức cược Minigames: {FormatBetLabel(capturedBet)}", false);
                };

                card.Controls.Add(chipBtn);
                collapsibleControls.Add(chipBtn);
                betChips.Add((chipBtn, capturedBet));

                chipCol++;
                if (chipCol >= chipCols)
                {
                    currentY += chipH + chipGap;
                    chipX = contentX;
                    chipCol = 0;
                }
                else
                {
                    chipX += chipW + chipGap;
                }
            }

            if (chipCol > 0)
            {
                currentY += chipH + chipGap;
            }

            refreshBetChips();
            currentY += 4;
        }

        foreach (var cmd in group.Commands)
        {
            // Only composite sequences or the farm combo should be full-width
            bool isFullWidth = cmd.IsSequence || (group.Id == "farm" && cmd.Id.Contains("combo", StringComparison.OrdinalIgnoreCase));

            int btnW;
            if (isFullWidth)
            {
                if (colIndex > 0)
                {
                    currentY += btnHeight + gap;
                    currentX = contentX;
                    colIndex = 0;
                }
                btnW = contentWidth;
            }
            else if (columns == 3)
            {
                btnW = (contentWidth - (2 * gap)) / 3; // ~98px
            }
            else
            {
                btnW = (contentWidth - gap) / 2; // ~149px
            }

            var btn = new CommandButton
            {
                Text = cmd.Label,
                Location = new Point(currentX, currentY),
                Size = new Size(btnW, btnHeight),
                Font = (group.Id == "gems_combo" || cmd.Label.Length > 11) ? new Font("Segoe UI", 8f) : DarkTheme.ButtonFont
            };

            DarkTheme.ApplyButtonStyle(btn, cmd.IsPrimary, isCooldown: false);
            string capturedGroupId = group.Id;
            btn.Click += async (s, e) => await OnCommandButtonClick(cmd, capturedGroupId);
            _cooldownManager.RegisterButton(btn, cmd);
            card.Controls.Add(btn);
            collapsibleControls.Add(btn);

            if (isFullWidth)
            {
                currentY += btnHeight + gap;
                currentX = contentX;
                colIndex = 0;
            }
            else
            {
                colIndex++;
                if (colIndex >= columns)
                {
                    currentY += btnHeight + gap;
                    currentX = contentX;
                    colIndex = 0;
                }
                else
                {
                    currentX += btnW + gap;
                }
            }
        }

        if (colIndex > 0)
        {
            currentY += btnHeight + gap;
        }

        int fullHeight = currentY + 4;
        card.Height = fullHeight;

        bool isExpanded = true;
        // Default gems_combo to collapsed so it does not clutter vertical space
        if (group.Id == "gems_combo")
        {
            isExpanded = false;
            btnToggle.Text = "▶";
            foreach (var c in collapsibleControls) c.Visible = false;
            card.Height = 34;
        }

        Action toggleAction = () =>
        {
            isExpanded = !isExpanded;
            btnToggle.Text = isExpanded ? "▼" : "▶";
            foreach (var c in collapsibleControls)
            {
                c.Visible = isExpanded;
            }
            card.Height = isExpanded ? fullHeight : 34;
        };

        btnToggle.Click += (s, e) => toggleAction();
        titleLabel.Click += (s, e) => toggleAction();

        return card;
    }

    private static string FormatBetLabel(string bet)
    {
        if (bet.Equals("all", StringComparison.OrdinalIgnoreCase))
            return "ALL";

        if (long.TryParse(bet, out long amount))
        {
            if (amount >= 1_000_000 && amount % 1_000_000 == 0)
                return $"{amount / 1_000_000}M";
            if (amount >= 1_000 && amount % 1_000 == 0)
                return $"{amount / 1_000}k";
        }

        return bet;
    }

    private string BuildEffectiveCommandText(CommandItem cmd, string? groupId, out string? activeBetLabel)
    {
        if (!string.IsNullOrEmpty(groupId) &&
            _selectedGroupBets.TryGetValue(groupId, out var selectedBet) &&
            !string.IsNullOrWhiteSpace(cmd.CommandText))
        {
            string baseCmd = cmd.CommandText.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            activeBetLabel = FormatBetLabel(selectedBet);
            return $"{baseCmd} {selectedBet}";
        }

        activeBetLabel = null;
        return cmd.CommandText ?? string.Empty;
    }

    private async Task OnCommandButtonClick(CommandItem cmd, string? groupId = null)
    {
        var status = DiscordService.CheckDiscordStatus(_config.DiscordProcessName);
        if (!status.IsAvailable)
        {
            _onStatusUpdate("🔴 Không tìm thấy Discord! Hãy mở Discord.", true);
            return;
        }

        // Smart Pre-Action Check (FR-001, FR-002, FR-003, FR-004)
        if (!string.IsNullOrWhiteSpace(cmd.PreCheckCommand))
        {
            _onStatusUpdate($"⏳ Đang gửi lệnh kiểm tra trước '{cmd.PreCheckCommand}'...", false);
            bool preSent = InputService.SendCommandToDiscord(cmd.PreCheckCommand, status.WindowHandle);
            if (!preSent)
            {
                _onStatusUpdate($"🔴 Gửi lệnh kiểm tra trước '{cmd.PreCheckCommand}' thất bại.", true);
                return;
            }

            var decision = await _showSyncConfirmation(cmd.PreCheckCommand, cmd.Label);

            if (decision == SyncActionResult.Cancel)
            {
                _onStatusUpdate($"⛔ Đã hủy lệnh '{cmd.Label}'.", false);
                return;
            }

            if (decision == SyncActionResult.UpdateAndExecute)
            {
                var syncRes = InventoryService.Instance.ParseAndSyncClipboard();
                _onStatusUpdate(syncRes.Message, !syncRes.Success);
            }
        }

        string effectiveCommandText = BuildEffectiveCommandText(cmd, groupId, out string? activeBetLabel);
        string displayLabel = activeBetLabel != null ? $"{cmd.Label} ({activeBetLabel})" : cmd.Label;

        _onStatusUpdate($"⏳ Đang gửi {displayLabel}...", false);

        await _cooldownManager.TriggerCommandAsync(cmd.Id, async (token) =>
        {
            bool success;
            if (cmd.IsSequence && cmd.Sequence != null)
            {
                success = await InputService.ExecuteSequenceAsync(cmd.Sequence, status.WindowHandle, token);
            }
            else
            {
                success = InputService.SendCommandToDiscord(effectiveCommandText, status.WindowHandle);
            }

            if (success)
            {
                // Subtle status bar tip on read-only commands (FR-005, US5)
                if (string.IsNullOrWhiteSpace(cmd.PreCheckCommand) &&
                    (cmd.CommandText == "owozoo" || cmd.CommandText == "owoinv" || cmd.CommandText == "owow" || cmd.CommandText == "owot" || cmd.CommandText == "owo team"))
                {
                    _onStatusUpdate($"🟢 Đã gửi {displayLabel}! 💡 Mẹo: Nhấn Ctrl+C kết quả trên Discord để đồng bộ kho.", false);
                }
                else
                {
                    _onStatusUpdate($"🟢 Đã gửi {displayLabel} thành công!", false);
                }

                // Battle count hook (FR-013, US4)
                if (cmd.Id == "battle" || cmd.Id == "combo_hb")
                {
                    BattleExecuted?.Invoke();
                }
            }
            else
            {
                _onStatusUpdate($"🔴 Thao tác gửi {displayLabel} bị gián đoạn.", true);
            }

            return success;
        });
    }
}
