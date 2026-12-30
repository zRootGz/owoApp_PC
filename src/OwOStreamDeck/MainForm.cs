using System.Drawing;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OwOStreamDeck.Models;
using OwOStreamDeck.Services;
using OwOStreamDeck.UI;

namespace OwOStreamDeck;

public class MainForm : Form
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

    private const int WM_HOTKEY = 0x0312;
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private const uint MOD_NONE = 0x0000;
    private const uint VK_F1 = 0x70;
    private const uint VK_F2 = 0x71;
    private const int HOTKEY_ID_F1 = 1;
    private const int HOTKEY_ID_F2 = 2;

    private readonly CommandConfig _config;
    private readonly AppSettings _settings;
    private readonly CooldownManager _cooldownManager;
    private readonly ClipboardMonitorService _clipboardMonitor;
    private readonly System.Windows.Forms.Timer _discordPollTimer;

    // Header controls
    private Panel _headerPanel = null!;
    private PictureBox _avatarBox = null!;
    private Label _titleLabel = null!;
    private Button _btnClipboardToggle = null!;
    private Button _btnAudioToggle = null!;
    private Button _btnMiniMode = null!;
    private Button _btnResetAll = null!;
    private Button _btnMinimize = null!;
    private Button _btnClose = null!;
    private ToolTip _toolTip = null!;

    // Layout & Feature States
    private bool _isSoundEnabled = true;
    private bool _isMiniMode = false;
    private Size _normalSize = new Size(360, 540);

    // Tab Bar controls
    private Panel _tabBarPanel = null!;
    private Button _btnTabStreamDeck = null!;
    private Button _btnTabTeamManager = null!;
    private Button _btnTabWeaponManager = null!;

    // Content Panels
    private Panel _contentPanel = null!;
    private StreamDeckControl _streamDeckControl = null!;
    private TeamManagerControl _teamManagerControl = null!;
    private WeaponManagerControl _weaponManagerControl = null!;
    private SyncConfirmationOverlay _syncOverlay = null!;

    // Status Bar controls
    private Panel _statusPanel = null!;
    private Label _lblStatus = null!;
    private Label _lblVersion = null!;

    public MainForm()
    {
        _config = ConfigService.LoadConfig();
        _settings = SettingsService.Load();
        _cooldownManager = new CooldownManager();
        _cooldownManager.CooldownCompleted += OnCooldownCompleted;
        _clipboardMonitor = new ClipboardMonitorService(_settings.ClipboardMonitorEnabled, UpdateStatus);

        _toolTip = new ToolTip
        {
            InitialDelay = 350,
            ReshowDelay = 150,
            AutoPopDelay = 4000
        };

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
            Font = new Font("Segoe UI", 8f, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = DarkTheme.DangerButton,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(68, 26),
            Cursor = Cursors.Hand
        };
        _btnResetAll.FlatAppearance.BorderSize = 0;
        _btnResetAll.FlatAppearance.MouseOverBackColor = DarkTheme.DangerButtonHover;
        _btnResetAll.Click += OnResetAllClick;
        _toolTip.SetToolTip(_btnResetAll, "Đặt lại toàn bộ thời gian hồi chiêu");

        _btnMiniMode = new Button
        {
            Text = "🗕",
            Font = DarkTheme.SmallButtonFont,
            ForeColor = DarkTheme.TextMuted,
            BackColor = Color.Transparent,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(26, 26),
            Cursor = Cursors.Hand
        };
        _btnMiniMode.FlatAppearance.BorderSize = 0;
        _btnMiniMode.FlatAppearance.MouseOverBackColor = DarkTheme.StandardButtonHover;
        _btnMiniMode.Click += OnMiniModeToggleClick;
        _toolTip.SetToolTip(_btnMiniMode, "Thu gọn giao diện (Mini Mode)");

        _btnAudioToggle = new Button
        {
            Text = "🔊",
            Font = DarkTheme.SmallButtonFont,
            ForeColor = DarkTheme.TextHeader,
            BackColor = Color.Transparent,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(26, 26),
            Cursor = Cursors.Hand
        };
        _btnAudioToggle.FlatAppearance.BorderSize = 0;
        _btnAudioToggle.FlatAppearance.MouseOverBackColor = DarkTheme.StandardButtonHover;
        _btnAudioToggle.Click += OnAudioToggleClick;
        _toolTip.SetToolTip(_btnAudioToggle, "Âm thanh thông báo: Bật");

        _btnClipboardToggle = new Button
        {
            Text = "📋",
            Font = DarkTheme.SmallButtonFont,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(26, 26),
            Cursor = Cursors.Hand
        };
        _btnClipboardToggle.FlatAppearance.BorderSize = 0;
        _btnClipboardToggle.FlatAppearance.MouseOverBackColor = DarkTheme.StandardButtonHover;
        _btnClipboardToggle.Click += OnClipboardToggleClick;
        UpdateClipboardToggleVisuals();

        _headerPanel.Controls.Add(_avatarBox);
        _headerPanel.Controls.Add(_titleLabel);
        _headerPanel.Controls.Add(_btnResetAll);
        _headerPanel.Controls.Add(_btnClipboardToggle);
        _headerPanel.Controls.Add(_btnAudioToggle);
        _headerPanel.Controls.Add(_btnMiniMode);
        _headerPanel.Controls.Add(_btnMinimize);
        _headerPanel.Controls.Add(_btnClose);

        _headerPanel.Resize += (s, e) => LayoutHeaderControls();
        LayoutHeaderControls();

        Controls.Add(_headerPanel);
    }

    private void LayoutHeaderControls()
    {
        int right = _headerPanel.ClientSize.Width;
        _btnClose.Location = new Point(right - 30, 6);
        _btnMinimize.Location = new Point(right - 58, 6);
        _btnMiniMode.Location = new Point(right - 86, 6);
        _btnAudioToggle.Location = new Point(right - 114, 6);
        _btnClipboardToggle.Location = new Point(right - 142, 6);
        _btnResetAll.Location = new Point(right - 214, 6);
        _avatarBox.Location = new Point(10, 7);
        _titleLabel.Location = new Point(38, 6);
        int titleRight = _isMiniMode ? (right - 148) : (right - 220);
        _titleLabel.Size = new Size(Math.Max(50, titleRight - 38), 26);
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

        const int pad = 12;
        const int gap = 4;
        int tabW = (ClientSize.Width - (pad * 2) - (gap * 2)) / 3; // ~109px

        _btnTabStreamDeck = new Button
        {
            Text = "🎮 Lệnh Nhanh",
            Location = new Point(pad, 3),
            Size = new Size(tabW, 28)
        };
        DarkTheme.ApplyTabButtonStyle(_btnTabStreamDeck, isActive: true);
        _btnTabStreamDeck.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _btnTabStreamDeck.Click += (s, e) => SwitchTab(0);

        _btnTabTeamManager = new Button
        {
            Text = "👥 Team",
            Location = new Point(pad + tabW + gap, 3),
            Size = new Size(tabW, 28)
        };
        DarkTheme.ApplyTabButtonStyle(_btnTabTeamManager, isActive: false);
        _btnTabTeamManager.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _btnTabTeamManager.Click += (s, e) => SwitchTab(1);

        _btnTabWeaponManager = new Button
        {
            Text = "⚔️ Vũ Khí",
            Location = new Point(pad + ((tabW + gap) * 2), 3),
            Size = new Size(tabW, 28)
        };
        DarkTheme.ApplyTabButtonStyle(_btnTabWeaponManager, isActive: false);
        _btnTabWeaponManager.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _btnTabWeaponManager.Click += (s, e) => SwitchTab(2);

        _tabBarPanel.Controls.Add(_btnTabStreamDeck);
        _tabBarPanel.Controls.Add(_btnTabTeamManager);
        _tabBarPanel.Controls.Add(_btnTabWeaponManager);

        _tabBarPanel.Resize += (s, e) =>
        {
            int w = (_tabBarPanel.ClientSize.Width - (pad * 2) - (gap * 2)) / 3;
            _btnTabStreamDeck.Location = new Point(pad, 3);
            _btnTabStreamDeck.Width = w;
            _btnTabTeamManager.Location = new Point(pad + w + gap, 3);
            _btnTabTeamManager.Width = w;
            _btnTabWeaponManager.Location = new Point(pad + ((w + gap) * 2), 3);
            _btnTabWeaponManager.Width = w;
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

        _weaponManagerControl = new WeaponManagerControl(_cooldownManager, UpdateStatus, _config.DiscordProcessName)
        {
            Visible = false
        };
        _weaponManagerControl.WeaponAssignedToSlot += OnWeaponAssignedToSlot;

        _contentPanel.Controls.Add(_syncOverlay);
        _contentPanel.Controls.Add(_streamDeckControl);
        _contentPanel.Controls.Add(_teamManagerControl);
        _contentPanel.Controls.Add(_weaponManagerControl);

        Controls.Add(_contentPanel);
        _contentPanel.BringToFront();
    }

    private void OnWeaponAssignedToSlot(int slotNumber, string weaponId)
    {
        _teamManagerControl.AssignWeaponToSlot(slotNumber, weaponId);
        UpdateStatus($"⚔️ Đã gán vũ khí #{weaponId} vào Slot {slotNumber} (Quản lý Team).", false);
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

    private void SwitchTab(int tabIndex)
    {
        DarkTheme.ApplyTabButtonStyle(_btnTabStreamDeck, isActive: tabIndex == 0);
        DarkTheme.ApplyTabButtonStyle(_btnTabTeamManager, isActive: tabIndex == 1);
        DarkTheme.ApplyTabButtonStyle(_btnTabWeaponManager, isActive: tabIndex == 2);

        _btnTabStreamDeck.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _btnTabTeamManager.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _btnTabWeaponManager.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        _streamDeckControl.Visible = tabIndex == 0;
        _teamManagerControl.Visible = tabIndex == 1;
        _weaponManagerControl.Visible = tabIndex == 2;

        if (tabIndex == 0) _streamDeckControl.BringToFront();
        else if (tabIndex == 1) _teamManagerControl.BringToFront();
        else _weaponManagerControl.BringToFront();
    }

    private void OnClipboardToggleClick(object? sender, EventArgs e)
    {
        _settings.ClipboardMonitorEnabled = !_settings.ClipboardMonitorEnabled;
        _clipboardMonitor.IsEnabled = _settings.ClipboardMonitorEnabled;
        SettingsService.Save(_settings);
        UpdateClipboardToggleVisuals();

        UpdateStatus(
            _settings.ClipboardMonitorEnabled
                ? "📋 Đã BẬT tự động đồng bộ Clipboard."
                : "📋 Đã TẮT tự động đồng bộ Clipboard.",
            false);
    }

    private void UpdateClipboardToggleVisuals()
    {
        bool enabled = _settings.ClipboardMonitorEnabled;
        _btnClipboardToggle.ForeColor = enabled ? DarkTheme.StatusOnline : DarkTheme.TextMuted;
        _btnClipboardToggle.BackColor = enabled ? DarkTheme.GroupBackground : Color.Transparent;
        _toolTip.SetToolTip(
            _btnClipboardToggle,
            enabled ? "Tự động đồng bộ Clipboard: Bật" : "Tự động đồng bộ Clipboard: Tắt");
    }

    private void OnResetAllClick(object? sender, EventArgs e)
    {
        _cooldownManager.ResetAll();
        _teamManagerControl.CancelActiveDeployment();
        UpdateStatus("🟢 Đã mở khóa toàn bộ nút & hủy trang bị!");
    }

    private void OnAudioToggleClick(object? sender, EventArgs e)
    {
        _isSoundEnabled = !_isSoundEnabled;
        _btnAudioToggle.Text = _isSoundEnabled ? "🔊" : "🔇";
        _btnAudioToggle.ForeColor = _isSoundEnabled ? DarkTheme.TextHeader : DarkTheme.TextMuted;
        _toolTip.SetToolTip(_btnAudioToggle, _isSoundEnabled ? "Âm thanh thông báo: Bật" : "Âm thanh thông báo: Tắt");
    }

    private void OnMiniModeToggleClick(object? sender, EventArgs e)
    {
        _isMiniMode = !_isMiniMode;

        if (_isMiniMode)
        {
            _normalSize = Size;
            SwitchTab(0);
            _tabBarPanel.Visible = false;
            _statusPanel.Visible = false;
            _btnResetAll.Visible = false;
            _titleLabel.Text = "OwO Mini";
            _btnMiniMode.Text = "🗖";
            _toolTip.SetToolTip(_btnMiniMode, "Mở rộng giao diện đầy đủ");
            _streamDeckControl.SetMiniMode(true);
            MinimumSize = new Size(360, 105);
            MaximumSize = new Size(360, 105);
            Size = new Size(360, 105);
        }
        else
        {
            MaximumSize = Size.Empty;
            MinimumSize = new Size(360, 480);
            Size = _normalSize;
            _titleLabel.Text = _config.AppTitle;
            _btnMiniMode.Text = "🗕";
            _toolTip.SetToolTip(_btnMiniMode, "Thu gọn giao diện (Mini Mode)");
            _btnResetAll.Visible = true;
            _tabBarPanel.Visible = true;
            _statusPanel.Visible = true;
            _streamDeckControl.SetMiniMode(false);
        }

        LayoutHeaderControls();
    }

    private void OnCooldownCompleted(string commandId)
    {
        if (!_isSoundEnabled)
            return;

        if (commandId is "combo_hb" or "pray")
        {
            try
            {
                AudioService.Instance.PlayNotification();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Audio cue playback failed: {ex.Message}");
            }
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            RegisterHotKey(Handle, HOTKEY_ID_F1, MOD_NONE, VK_F1);
            RegisterHotKey(Handle, HOTKEY_ID_F2, MOD_NONE, VK_F2);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to register global hotkeys: {ex.Message}");
        }

        try
        {
            AddClipboardFormatListener(Handle);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to register clipboard listener: {ex.Message}");
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try
        {
            RemoveClipboardFormatListener(Handle);
        }
        catch
        {
        }

        try
        {
            UnregisterHotKey(Handle, HOTKEY_ID_F1);
            UnregisterHotKey(Handle, HOTKEY_ID_F2);
        }
        catch
        {
        }
        base.OnFormClosed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            int hotkeyId = m.WParam.ToInt32();
            if (hotkeyId == HOTKEY_ID_F1)
            {
                _ = _streamDeckControl.TriggerCommandById("combo_hb");
            }
            else if (hotkeyId == HOTKEY_ID_F2)
            {
                _ = _streamDeckControl.TriggerCommandById("pray");
            }
        }
        else if (m.Msg == WM_CLIPBOARDUPDATE)
        {
            _clipboardMonitor.OnClipboardUpdate();
        }
        base.WndProc(ref m);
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

    protected override void OnActivated(EventArgs e)
    {
        this.ActiveControl = null;
        base.OnActivated(e);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        this.ActiveControl = null;
        base.OnDeactivate(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _discordPollTimer.Stop();
            _discordPollTimer.Dispose();
            _clipboardMonitor.Dispose();
        }
        base.Dispose(disposing);
    }
}
