using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace OwOStreamDeck.Services;

public record DiscordStatusInfo(bool IsAvailable, IntPtr WindowHandle, string StatusMessage, bool IsError);

public static class DiscordService
{
    public const int WM_NCLBUTTONDOWN = 0x00A1;
    public const int HT_CAPTION = 0x2;

    [DllImport("user32.dll")]
    public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsIconic(IntPtr hWnd); // Is Minimized

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    public static DiscordStatusInfo CheckDiscordStatus(string targetProcessName = "Discord")
    {
        var (found, hWnd, procName) = FindDiscordWindow(targetProcessName);

        if (!found)
        {
            return new DiscordStatusInfo(
                IsAvailable: false,
                WindowHandle: IntPtr.Zero,
                StatusMessage: "🔴 Chưa tìm thấy Discord",
                IsError: true
            );
        }

        if (IsIconic(hWnd))
        {
            return new DiscordStatusInfo(
                IsAvailable: true,
                WindowHandle: hWnd,
                StatusMessage: "🟡 Discord đang bị thu nhỏ",
                IsError: false
            );
        }

        return new DiscordStatusInfo(
            IsAvailable: true,
            WindowHandle: hWnd,
            StatusMessage: "🟢 Discord kết nối",
            IsError: false
        );
    }

    public static (bool IsFound, IntPtr WindowHandle, string ProcessName) FindDiscordWindow(string targetProcessName = "Discord")
    {
        var discordProcesses = Process.GetProcessesByName(targetProcessName);
        if (discordProcesses.Length == 0)
        {
            discordProcesses = Process.GetProcessesByName("DiscordCanary");
            if (discordProcesses.Length == 0)
                discordProcesses = Process.GetProcessesByName("DiscordPTB");
        }

        if (discordProcesses.Length == 0)
        {
            return (false, IntPtr.Zero, string.Empty);
        }

        var processIds = new HashSet<uint>(discordProcesses.Select(p => (uint)p.Id));

        IntPtr bestHwnd = IntPtr.Zero;

        // Try MainWindowHandle first
        foreach (var proc in discordProcesses)
        {
            try
            {
                if (proc.MainWindowHandle != IntPtr.Zero && IsWindowVisible(proc.MainWindowHandle))
                {
                    bestHwnd = proc.MainWindowHandle;
                    break;
                }
            }
            catch
            {
            }
        }

        // If MainWindowHandle is Zero, enumerate top-level windows
        if (bestHwnd == IntPtr.Zero)
        {
            EnumWindows((hWnd, lParam) =>
            {
                if (!IsWindowVisible(hWnd))
                    return true;

                GetWindowThreadProcessId(hWnd, out uint pid);
                if (processIds.Contains(pid))
                {
                    int length = GetWindowTextLength(hWnd);
                    if (length > 0)
                    {
                        var sb = new StringBuilder(length + 1);
                        GetWindowText(hWnd, sb, sb.Capacity);
                        string title = sb.ToString();

                        if (!string.IsNullOrWhiteSpace(title))
                        {
                            bestHwnd = hWnd;
                            return false; // Found main window
                        }
                    }
                }
                return true;
            }, IntPtr.Zero);
        }

        bool found = bestHwnd != IntPtr.Zero && IsWindow(bestHwnd);
        return (found, bestHwnd, discordProcesses[0].ProcessName);
    }

    public static bool EnsureDiscordFocused(IntPtr discordHwnd)
    {
        if (discordHwnd == IntPtr.Zero || !IsWindow(discordHwnd))
            return false;

        return SetForegroundWindow(discordHwnd);
    }
}
