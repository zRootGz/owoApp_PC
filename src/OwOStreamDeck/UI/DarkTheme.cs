using System.Drawing;
using System.Windows.Forms;

namespace OwOStreamDeck.UI;

public static class DarkTheme
{
    // Background Colors
    public static readonly Color WindowBackground = Color.FromArgb(49, 51, 56);     // #313338
    public static readonly Color HeaderBackground = Color.FromArgb(30, 31, 34);     // #1E1F22
    public static readonly Color GroupBackground = Color.FromArgb(43, 45, 49);      // #2B2D31
    public static readonly Color StatusBarBackground = Color.FromArgb(30, 31, 34);  // #1E1F22
    public static readonly Color TabBarBackground = Color.FromArgb(30, 31, 34);     // #1E1F22

    // Input Box Colors
    public static readonly Color InputBackground = Color.FromArgb(30, 31, 34);      // #1E1F22
    public static readonly Color InputBorder = Color.FromArgb(56, 58, 64);          // #383A40
    public static readonly Color InputText = Color.FromArgb(255, 255, 255);         // #FFFFFF

    // Tab Colors
    public static readonly Color TabActive = Color.FromArgb(56, 58, 64);            // #383A40
    public static readonly Color TabInactive = Color.FromArgb(30, 31, 34);          // #1E1F22
    public static readonly Color TabActiveText = Color.FromArgb(255, 255, 255);     // #FFFFFF
    public static readonly Color TabInactiveText = Color.FromArgb(148, 155, 164);   // #949BA4

    // Button Colors
    public static readonly Color PrimaryButton = Color.FromArgb(88, 101, 242);      // #5865F2 (Blurple)
    public static readonly Color PrimaryButtonHover = Color.FromArgb(71, 82, 196); // #4752C4
    public static readonly Color StandardButton = Color.FromArgb(56, 58, 64);       // #383A40
    public static readonly Color StandardButtonHover = Color.FromArgb(78, 80, 88); // #4E5058

    // Cooldown State Colors
    public static readonly Color CooldownButton = Color.FromArgb(30, 31, 34);       // #1E1F22
    public static readonly Color CooldownText = Color.FromArgb(148, 155, 164);      // #949BA4

    // Action / Control Colors
    public static readonly Color DangerButton = Color.FromArgb(218, 55, 60);        // #DA373C (Discord Red)
    public static readonly Color DangerButtonHover = Color.FromArgb(161, 40, 40);   // #A12828

    // Text Colors
    public static readonly Color TextPrimary = Color.FromArgb(255, 255, 255);       // #FFFFFF
    public static readonly Color TextHeader = Color.FromArgb(219, 222, 225);        // #DBDEE1
    public static readonly Color TextMuted = Color.FromArgb(148, 155, 164);         // #949BA4

    // Status Colors
    public static readonly Color StatusOnline = Color.FromArgb(87, 242, 135);       // #57F287
    public static readonly Color StatusOffline = Color.FromArgb(237, 66, 69);       // #ED4245
    public static readonly Color StatusWarning = Color.FromArgb(254, 231, 92);      // #FEE75C

    // Fonts
    public static readonly Font HeaderFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font GroupHeaderFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font ButtonFont = new Font("Segoe UI", 9f, FontStyle.Bold);
    public static readonly Font SmallButtonFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font StatusFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font InputFont = new Font("Segoe UI", 9f, FontStyle.Regular);
    public static readonly Font TabFont = new Font("Segoe UI", 9f, FontStyle.Bold);

    public static void ApplyButtonStyle(Button btn, bool isPrimary, bool isCooldown = false)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.Font = ButtonFont;
        btn.Cursor = Cursors.Hand;

        if (isCooldown)
        {
            btn.BackColor = CooldownButton;
            btn.ForeColor = CooldownText;
            btn.FlatAppearance.MouseOverBackColor = CooldownButton;
            btn.FlatAppearance.MouseDownBackColor = CooldownButton;
        }
        else if (isPrimary)
        {
            btn.BackColor = PrimaryButton;
            btn.ForeColor = TextPrimary;
            btn.FlatAppearance.MouseOverBackColor = PrimaryButtonHover;
            btn.FlatAppearance.MouseDownBackColor = PrimaryButton;
        }
        else
        {
            btn.BackColor = StandardButton;
            btn.ForeColor = TextPrimary;
            btn.FlatAppearance.MouseOverBackColor = StandardButtonHover;
            btn.FlatAppearance.MouseDownBackColor = StandardButton;
        }
    }

    public static void ApplyInputStyle(TextBox txt)
    {
        txt.BackColor = InputBackground;
        txt.ForeColor = InputText;
        txt.BorderStyle = BorderStyle.FixedSingle;
        txt.Font = InputFont;
    }

    public static void ApplyTabButtonStyle(Button btn, bool isActive)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.Font = TabFont;
        btn.Cursor = Cursors.Hand;

        if (isActive)
        {
            btn.BackColor = TabActive;
            btn.ForeColor = TabActiveText;
            btn.FlatAppearance.MouseOverBackColor = TabActive;
        }
        else
        {
            btn.BackColor = TabInactive;
            btn.ForeColor = TabInactiveText;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 45, 49);
        }
    }

    public static Color GetRarityColor(string? rarity)
    {
        return (rarity?.Trim().ToLowerInvariant()) switch
        {
            "fabled" => Color.FromArgb(244, 114, 182),     // Vibrant Pink
            "legendary" => Color.FromArgb(250, 204, 21),   // Gold
            "mythic" => Color.FromArgb(192, 132, 252),     // Vivid Purple
            "epic" => Color.FromArgb(129, 140, 248),       // Indigo / Blurple Light
            "rare" => Color.FromArgb(56, 189, 248),        // Sky Blue
            "uncommon" => Color.FromArgb(74, 222, 128),    // Emerald Green
            "common" => Color.FromArgb(181, 186, 193),     // Light Gray
            _ => TextMuted
        };
    }

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", ExactSpelling = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    public static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string? pszSubIdList);

    public static void ApplyDarkScrollTheme(IntPtr handle)
    {
        if (handle == IntPtr.Zero) return;
        try
        {
            SetWindowTheme(handle, "DarkMode_Explorer", null);
        }
        catch
        {
        }
    }
}
