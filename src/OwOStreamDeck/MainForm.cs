using System.Drawing;
using System.IO;
using System.Windows.Forms;
using OwOStreamDeck.Models;
using OwOStreamDeck.Services;
using OwOStreamDeck.UI;

namespace OwOStreamDeck;

public class MainForm : Form
{
    private readonly CommandConfig _config;
    private readonly CooldownManager _cooldownManager;
    private readonly System.Windows.Forms.Timer _discordPollTimer;

    // Header controls
    private Panel _headerPanel = null!;
    private PictureBox _avatarBox = null!;
    private Label _titleLabel = null!;
    private Button _btnResetAll = null!;
    private Button _btnMinimize = null!;
    private Button _btnClose = null!;

    // Tab Bar controls
    private Panel _tabBarPanel = null!;
    private Button _btnTabStreamDeck = null!;
    private Button _btnTabTeamManager = null!;

    // Content Panels
    private Panel _contentPanel = null!;
    private StreamDeckControl _streamDeckControl = null!;
    private TeamManagerControl _teamManagerControl = null!;
    private SyncConfirmationOverlay _syncOverlay = null!;

    // Status Bar controls
    private Panel _statusPanel = null!;
    private Label _lblStatus = null!;
    private Label _lblVersion = null!;

    public MainForm()
    {
        _config = ConfigService.LoadConfig();
        _cooldownManager = new CooldownManager();

        InitializeWindowProperties();
        BuildHeader();
        BuildTabBar();
        BuildStatusBar();
        BuildContentArea();

        // Background timer to poll Discord process connection
        _discordPollTimer = new System.Windows.Forms.Timer
        {
            Interval = 2500
        };
        _discordPollTimer.Tick += (s, e) => UpdateDiscordStatusLabel();
        _discordPollTimer.Start();

        UpdateDiscordStatusLabel();
    }

    private void InitializeWindowProperties()
    {
        Text = _config.AppTitle;
        ClientSize = new Size(360, 540);
        MinimumSize = new Size(360, 480);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        BackColor = DarkTheme.WindowBackground;
        DoubleBuffered = true;

        string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.ico");
        if (File.Exists(icoPath))
        {
            try
            {
                Icon = new Icon(icoPath);
            }
            catch
            {
            }
        }
    }

    private void BuildHeader()
    {
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 38,
            BackColor = DarkTheme.HeaderBackground
        };

        _avatarBox = new PictureBox
        {
            Size = new Size(24, 24),
            Location = new Point(10, 7),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Cursor = Cursors.SizeAll
        };
        _avatarBox.MouseDown += OnHeaderMouseDown;

        string pngPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.png");
        if (File.Exists(pngPath))
        {
            try
            {
                using var temp = Image.FromFile(pngPath);
                _avatarBox.Image = new Bitmap(temp);
            }
            catch
            {
            }
        }

        _titleLabel = new Label
        {
            Text = _config.AppTitle,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = DarkTheme.TextHeader,
            TextAlign = ContentAlignment.MiddleLeft
        };

        // Window dragging support on header
        _headerPanel.MouseDown += OnHeaderMouseDown;
        _titleLabel.MouseDown += OnHeaderMouseDown;

        _btnClose = new Button
        {
            Text = "✕",
            Font = DarkTheme.ButtonFont,
            ForeColor = DarkTheme.TextMuted,
            BackColor = Color.Transparent,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(26, 26),
            Cursor = Cursors.Hand
        };
        _btnClose.FlatAppearance.BorderSize = 0;
        _btnClose.FlatAppearance.MouseOverBackColor = DarkTheme.DangerButton;
        _btnClose.FlatAppearance.MouseDownBackColor = DarkTheme.DangerButtonHover;
        _btnClose.Click += (s, e) => Close();

        _btnMinimize = new Button
        {
            Text = "—",
            Font = DarkTheme.SmallButtonFont,
            ForeColor = DarkTheme.TextMuted,
            BackColor = Color.Transparent,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(26, 26),
            Cursor = Cursors.Hand
        };
        _btnMinimize.FlatAppearance.BorderSize = 0;
        _btnMinimize.FlatAppearance.MouseOverBackColor = DarkTheme.StandardButtonHover;
        _btnMinimize.Click += (s, e) => WindowState = FormWindowState.Minimized;

        _btnResetAll = new Button
        {
            Text = "Reset All",
            Font = DarkTheme.SmallButtonFont,
            ForeColor = Color.White,
            BackColor = DarkTheme.DangerButton,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(76, 26),
            Cursor = Cursors.Hand
        };
        _btnResetAll.FlatAppearance.BorderSize = 0;
        _btnResetAll.FlatAppearance.MouseOverBackColor = DarkTheme.DangerButtonHover;
        _btnResetAll.Click += OnResetAllClick;

        _headerPanel.Controls.Add(_avatarBox);
        _headerPanel.Controls.Add(_titleLabel);
        _headerPanel.Controls.Add(_btnResetAll);
        _headerPanel.Controls.Add(_btnMinimize);
        _headerPanel.Controls.Add(_btnClose);

        _headerPanel.Resize += (s, e) => LayoutHeaderControls();
        LayoutHeaderControls();

        Controls.Add(_headerPanel);
    }

    private void LayoutHeaderControls()
    {
        int right = _headerPanel.ClientSize.Width;
        _btnClose.Location = new Point(right - 34, 6);
        _btnMinimize.Location = new Point(right - 64, 6);
        _btnResetAll.Location = new Point(right - 146, 6);
        _avatarBox.Location = new Point(10, 7);
        _titleLabel.Location = new Point(38, 6);
        _titleLabel.Size = new Size(Math.Max(50, right - 188), 26);
    }

    private void BuildTabBar()
    {
        _tabBarPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 34,
            BackColor = DarkTheme.TabBarBackground,
            Padding = new Padding(12, 3, 12, 3)
        };

        int tabW = (ClientSize.Width - 30) / 2; // ~165px

        _btnTabStreamDeck = new Button
        {
            Text = "🎮 Lệnh Nhanh",
            Location = new Point(12, 3),
            Size = new Size(tabW, 28)
        };
        DarkTheme.ApplyTabButtonStyle(_btnTabStreamDeck, isActive: true);
        _btnTabStreamDeck.Click += (s, e) => SwitchTab(isStreamDeck: true);

        _btnTabTeamManager = new Button
        {
            Text = "👥 Quản lý Team",
            Location = new Point(12 + tabW + 6, 3),
            Size = new Size(tabW, 28)
        };
        DarkTheme.ApplyTabButtonStyle(_btnTabTeamManager, isActive: false);
        _btnTabTeamManager.Click += (s, e) => SwitchTab(isStreamDeck: false);

        _tabBarPanel.Controls.Add(_btnTabStreamDeck);
        _tabBarPanel.Controls.Add(_btnTabTeamManager);

        _tabBarPanel.Resize += (s, e) =>
        {
            int w = (_tabBarPanel.ClientSize.Width - 30) / 2;
            _btnTabStreamDeck.Width = w;
            _btnTabTeamManager.Left = 12 + w + 6;
            _btnTabTeamManager.Width = w;
        };

        Controls.Add(_tabBarPanel);
    }

    private void BuildStatusBar()
    {
        _statusPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 26,
            BackColor = DarkTheme.StatusBarBackground
        };

        _lblStatus = new Label
        {
            Text = "Đang kiểm tra Discord...",
            Font = DarkTheme.StatusFont,
            ForeColor = DarkTheme.TextMuted,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lblVersion = new Label
        {
            Text = "v1.1.0",
            Font = DarkTheme.StatusFont,
            ForeColor = DarkTheme.TextMuted,
            Size = new Size(55, 18),
            TextAlign = ContentAlignment.MiddleRight
        };

        _statusPanel.Controls.Add(_lblStatus);
        _statusPanel.Controls.Add(_lblVersion);

        _statusPanel.Resize += (s, e) => LayoutStatusControls();
        LayoutStatusControls();

        Controls.Add(_statusPanel);
    }

    private void LayoutStatusControls()
    {
        int right = _statusPanel.ClientSize.Width;
        _lblVersion.Location = new Point(right - 65, 4);
        _lblStatus.Location = new Point(10, 4);
        _lblStatus.Size = new Size(Math.Max(50, right - 75), 18);
    }

    private void BuildContentArea()
    {
        _contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = DarkTheme.WindowBackground
        };

        _syncOverlay = new SyncConfirmationOverlay
        {
            Visible = false
        };

        _streamDeckControl = new StreamDeckControl(
            _config,
            _cooldownManager,
            UpdateStatus,
            (preCheck, original) => _syncOverlay.ShowConfirmationAsync(preCheck, original))
        {
            Visible = true
        };
        _streamDeckControl.BattleExecuted += OnBattleExecuted;

        _teamManagerControl = new TeamManagerControl(_cooldownManager, UpdateStatus)
        {
            Visible = false
        };

        _contentPanel.Controls.Add(_syncOverlay);
        _contentPanel.Controls.Add(_streamDeckControl);
        _contentPanel.Controls.Add(_teamManagerControl);

        Controls.Add(_contentPanel);
        _contentPanel.BringToFront();
    }

    private void OnBattleExecuted()
    {
        var activePets = _teamManagerControl.GetActiveTeamPetNames();
        if (activePets.Count > 0)
        {
            InventoryService.Instance.IncrementBattleCount(activePets);
            UpdateStatus($"⚔️ Đã cộng 1 lượt xuất trận cho {string.Join(", ", activePets)}!");
        }
    }

    private void SwitchTab(bool isStreamDeck)
    {
        DarkTheme.ApplyTabButtonStyle(_btnTabStreamDeck, isActive: isStreamDeck);
        DarkTheme.ApplyTabButtonStyle(_btnTabTeamManager, isActive: !isStreamDeck);

        if (isStreamDeck)
        {
            _streamDeckControl.Visible = true;
            _teamManagerControl.Visible = false;
            _streamDeckControl.BringToFront();
        }
        else
        {
            _teamManagerControl.Visible = true;
            _streamDeckControl.Visible = false;
            _teamManagerControl.BringToFront();
        }
    }

    private void OnResetAllClick(object? sender, EventArgs e)
    {
        _cooldownManager.ResetAll();
        _teamManagerControl.CancelActiveDeployment();
        UpdateStatus("🟢 Đã mở khóa toàn bộ nút & hủy trang bị!");
    }

    private void UpdateDiscordStatusLabel()
    {
        var status = DiscordService.CheckDiscordStatus(_config.DiscordProcessName);
        _lblStatus.Text = status.StatusMessage;
        _lblStatus.ForeColor = status.IsError
            ? DarkTheme.StatusOffline
            : (status.StatusMessage.Contains("thu nhỏ") ? DarkTheme.StatusWarning : DarkTheme.StatusOnline);
    }

    private void UpdateStatus(string message, bool isError = false)
    {
        _lblStatus.Text = message;
        _lblStatus.ForeColor = isError ? DarkTheme.StatusOffline : DarkTheme.StatusOnline;
    }

    private void OnHeaderMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            DiscordService.ReleaseCapture();
            DiscordService.SendMessage(Handle, DiscordService.WM_NCLBUTTONDOWN, DiscordService.HT_CAPTION, 0);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _discordPollTimer.Stop();
            _discordPollTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
