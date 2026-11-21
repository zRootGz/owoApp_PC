using System.Drawing;
using System.Windows.Forms;

namespace OwOStreamDeck.UI;

/// <summary>
/// A Panel that disables automatic scroll jumping when child controls receive focus.
/// Overrides ScrollToControl to maintain the current scroll position and applies dark mode scrollbars.
/// </summary>
public class NonJumpingPanel : Panel
{
    public NonJumpingPanel()
    {
        DoubleBuffered = true;
        AutoScroll = true;
    }

    protected override Point ScrollToControl(Control activeControl)
    {
        return this.AutoScrollPosition;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkTheme.ApplyDarkScrollTheme(Handle);
    }
}
