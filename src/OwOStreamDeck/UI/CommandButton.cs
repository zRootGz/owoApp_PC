using System.Windows.Forms;

namespace OwOStreamDeck.UI;

/// <summary>
/// A non-selectable Button that prevents WinForms from taking or switching focus on click.
/// Ensures that clicking from another window (e.g. browser, Discord) activates the command
/// immediately without causing scroll jumps or focus restoration jitter.
/// </summary>
public class CommandButton : Button
{
    public CommandButton()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }
}
