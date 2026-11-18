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
    private FlowLayoutPanel _bodyFlow = null!;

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
        AutoScroll = true;
        BackColor = DarkTheme.WindowBackground;
        Padding = new Padding(12, 6, 12, 6);
    }

    private void BuildUI()
    {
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

        Controls.Add(_bodyFlow);
    }

    private Control CreateGroupCard(CommandGroup group)
    {
        const int cardWidth = 320;
        const int btnHeight = 34;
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
            Size = new Size(contentWidth, 22),
            TextAlign = ContentAlignment.MiddleLeft
        };
        card.Controls.Add(titleLabel);

        int columns = (group.Id == "management" || group.Commands.Count >= 6) ? 3 : 2;

        int currentY = 32;
        int currentX = contentX;
        int colIndex = 0;

        foreach (var cmd in group.Commands)
        {
            bool isFullWidth = cmd.IsSequence || cmd.Id.Contains("combo", StringComparison.OrdinalIgnoreCase);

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

            var btn = new Button
            {
                Text = cmd.Label,
                Location = new Point(currentX, currentY),
                Size = new Size(btnW, btnHeight)
            };

            DarkTheme.ApplyButtonStyle(btn, cmd.IsPrimary, isCooldown: false);
            btn.Click += async (s, e) => await OnCommandButtonClick(cmd);
            _cooldownManager.RegisterButton(btn, cmd);
            card.Controls.Add(btn);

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

        card.Height = currentY + 4;
        return card;
    }

    private async Task OnCommandButtonClick(CommandItem cmd)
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

        _onStatusUpdate($"⏳ Đang gửi {cmd.Label}...", false);

        await _cooldownManager.TriggerCommandAsync(cmd.Id, async (token) =>
        {
            bool success;
            if (cmd.IsSequence && cmd.Sequence != null)
            {
                success = await InputService.ExecuteSequenceAsync(cmd.Sequence, status.WindowHandle, token);
            }
            else
            {
                success = InputService.SendCommandToDiscord(cmd.CommandText ?? string.Empty, status.WindowHandle);
            }

            if (success)
            {
                // Subtle status bar tip on read-only commands (FR-005, US5)
                if (string.IsNullOrWhiteSpace(cmd.PreCheckCommand) &&
                    (cmd.CommandText == "owozoo" || cmd.CommandText == "owoinv" || cmd.CommandText == "owow" || cmd.CommandText == "owot" || cmd.CommandText == "owo team"))
                {
                    _onStatusUpdate($"🟢 Đã gửi {cmd.Label}! 💡 Mẹo: Nhấn Ctrl+C kết quả trên Discord để đồng bộ kho.", false);
                }
                else
                {
                    _onStatusUpdate($"🟢 Đã gửi {cmd.Label} thành công!", false);
                }

                // Battle count hook (FR-013, US4)
                if (cmd.Id == "battle" || cmd.Id == "combo_hb")
                {
                    BattleExecuted?.Invoke();
                }
            }
            else
            {
                _onStatusUpdate($"🔴 Thao tác gửi {cmd.Label} bị gián đoạn.", true);
            }

            return success;
        });
    }
}
