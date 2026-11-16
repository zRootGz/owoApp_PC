using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using OwOStreamDeck.Models;

namespace OwOStreamDeck.UI;

public class SyncConfirmationOverlay : UserControl
{
    private TaskCompletionSource<SyncActionResult>? _tcs;

    private Panel _cardPanel = null!;
    private Label _lblTitle = null!;
    private Label _lblMessage = null!;
    private Button _btnUpdateAndRun = null!;
    private Button _btnSkipAndRun = null!;
    private Button _btnCancel = null!;

    public SyncConfirmationOverlay()
    {
        InitializeOverlay();
    }

    private void InitializeOverlay()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(200, 17, 18, 20); // Dark semi-transparent scrim
        Visible = false;

        // Inner dialog card
        _cardPanel = new Panel
        {
            Size = new Size(320, 240),
            BackColor = Color.FromArgb(30, 31, 34), // #1E1F22
            BorderStyle = BorderStyle.None
        };
        _cardPanel.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(56, 58, 64), 1.5f); // #383A40
            e.Graphics.DrawRectangle(pen, 0, 0, _cardPanel.Width - 1, _cardPanel.Height - 1);
        };

        _lblTitle = new Label
        {
            Text = "📋 Xác nhận & Đồng bộ Kho",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(12, 12),
            Size = new Size(296, 26),
            TextAlign = ContentAlignment.MiddleLeft
        };
        _cardPanel.Controls.Add(_lblTitle);

        _lblMessage = new Label
        {
            Text = "Đã gửi lệnh kiểm tra trước vào Discord.\nHãy nhấn Ctrl+C kết quả từ Discord để cập nhật kho đồ trước khi thực hiện lệnh.",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            ForeColor = Color.FromArgb(219, 222, 225), // #DBDEE1
            Location = new Point(12, 42),
            Size = new Size(296, 60),
            TextAlign = ContentAlignment.TopLeft
        };
        _cardPanel.Controls.Add(_lblMessage);

        // 1. Primary Button: Update and Run
        _btnUpdateAndRun = new Button
        {
            Text = "📋 Đã Copy - Cập nhật & Chạy",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Location = new Point(12, 110),
            Size = new Size(296, 34),
            Cursor = Cursors.Hand
        };
        DarkTheme.ApplyButtonStyle(_btnUpdateAndRun, isPrimary: true);
        _btnUpdateAndRun.Click += (s, e) => CompleteAction(SyncActionResult.UpdateAndExecute);
        _cardPanel.Controls.Add(_btnUpdateAndRun);

        // 2. Secondary Button: Skip and Run
        _btnSkipAndRun = new Button
        {
            Text = "⚡ Bỏ qua & Chạy luôn",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            Location = new Point(12, 150),
            Size = new Size(296, 32),
            Cursor = Cursors.Hand
        };
        DarkTheme.ApplyButtonStyle(_btnSkipAndRun, isPrimary: false);
        _btnSkipAndRun.Click += (s, e) => CompleteAction(SyncActionResult.SkipAndExecute);
        _cardPanel.Controls.Add(_btnSkipAndRun);

        // 3. Cancel Button
        _btnCancel = new Button
        {
            Text = "✕ Hủy bỏ lệnh",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            Location = new Point(12, 188),
            Size = new Size(296, 32),
            Cursor = Cursors.Hand
        };
        ApplyCancelButtonStyle(_btnCancel);
        _btnCancel.Click += (s, e) => CompleteAction(SyncActionResult.Cancel);
        _cardPanel.Controls.Add(_btnCancel);

        Controls.Add(_cardPanel);
        Resize += (s, e) => CenterCard();
        CenterCard();
    }

    private void CenterCard()
    {
        if (_cardPanel != null && Width > 0 && Height > 0)
        {
            _cardPanel.Location = new Point(
                Math.Max(0, (Width - _cardPanel.Width) / 2),
                Math.Max(0, (Height - _cardPanel.Height) / 2)
            );
        }
    }

    private static void ApplyCancelButtonStyle(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = Color.FromArgb(218, 55, 60); // #DA373C
        btn.ForeColor = Color.White;
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(190, 45, 50);
        btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(160, 35, 40);
    }

    /// <summary>
    /// Displays the confirmation dialog asynchronously and awaits user selection.
    /// </summary>
    public Task<SyncActionResult> ShowConfirmationAsync(string preCheckCommand, string originalCommand)
    {
        _lblMessage.Text = $"Đã gửi lệnh kiểm tra trước '{preCheckCommand}' vào Discord!\n" +
                           $"👉 Hãy copy kết quả từ Discord (Ctrl + C) để đồng bộ kho trước khi thực hiện '{originalCommand}'.";

        CenterCard();
        Visible = true;
        BringToFront();

        _tcs = new TaskCompletionSource<SyncActionResult>();
        return _tcs.Task;
    }

    private void CompleteAction(SyncActionResult result)
    {
        Visible = false;
        _tcs?.TrySetResult(result);
    }
}
