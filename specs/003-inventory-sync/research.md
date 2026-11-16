# Technical Research: Dropdown Stability, OwO Regex Parser & Multi-Page Armory

**Feature**: `003-inventory-sync` | **Date**: 2026-11-16

---

## 1. ComboBox Dropdown Auto-Retract Bug under `WS_EX_NOACTIVATE`

### Problem Statement
`MainForm` employs `WS_EX_NOACTIVATE = 0x08000000` to prevent stealing foreground focus from the Discord client when users click macro buttons. However, in Windows Forms:
- A `ComboBox` popup window (`ComboLBox`) relies on active focus transitions.
- Under `WS_EX_NOACTIVATE`, when the user clicks the ComboBox button or edit box, Windows sends `WM_MOUSEACTIVATE` returning `MA_NOACTIVATE`.
- The ComboBox creates its drop-down list window, but because parent window activation is suppressed, the popup immediately detects a loss of focus and automatically collapses.

### Solution: Selective `WM_MOUSEACTIVATE` Interception in `WndProc`
Windows sends `WM_MOUSEACTIVATE (0x0021)` to the top-level form whenever the user clicks within the window. The form can return:
- `MA_ACTIVATE (1)`: Activates the window and passes the mouse message to the child control.
- `MA_NOACTIVATE (3)`: Passes the mouse message without activating the window.

```csharp
[DllImport("user32.dll")]
private static extern IntPtr WindowFromPoint(Point point);

protected override void WndProc(ref Message m)
{
    const int WM_MOUSEACTIVATE = 0x0021;
    const int MA_ACTIVATE = 1;
    const int MA_NOACTIVATE = 3;

    if (m.Msg == WM_MOUSEACTIVATE)
    {
        Point screenPos = Cursor.Position;
        IntPtr targetHwnd = WindowFromPoint(screenPos);
        Control? targetControl = Control.FromHandle(targetHwnd) ?? Control.FromChildHandle(targetHwnd);

        if (IsInputControl(targetControl))
        {
            m.Result = (IntPtr)MA_ACTIVATE;
            return;
        }

        m.Result = (IntPtr)MA_NOACTIVATE;
        return;
    }

    base.WndProc(ref m);
}

private static bool IsInputControl(Control? ctrl)
{
    while (ctrl != null)
    {
        if (ctrl is ComboBox || ctrl is TextBox)
            return true;
        ctrl = ctrl.Parent;
    }
    return false;
}
```

### Result
- Clicking `ComboBox` or `TextBox`: `MA_ACTIVATE` is returned. The window receives focus smoothly, the dropdown list expands stably, mouse hovering/scrolling works without interruption, and keyboard entry is enabled.
- Clicking Command Buttons (`Hunt`, `Battle`, `Combo`, `Deploy`): `MA_NOACTIVATE` is returned. Focus remains locked on Discord with zero focus theft.

---

## 2. OwO Bot Weapon Output Format & Regex Specification

### Real-World Sample
```text
## 🗡️ <@769557228189253683>'s Weapons
**Weapon Filters:** `None`
`G7UM0K` <:epic:416520722987614208><:ebow:535283614334844937><:rdstrike:1472824540554858629> **Bow** 68.6%
`G7UM0J` <:rare:416520066629107712><:rstithe:1456101004549296262><:rswarm:1449614479561195533> **Soul Tithe** 46%
`G7UM0G` <:mythic:416520808501084162><:msythe:618001308426960896><:mlifesteal:548729400078893057> **Culling Scythe** 89.5%
```

### Named Group Regex Pattern
```regex
`(?<id>[A-Z0-9]+)`\s+<:(?<rarity>[a-z]+):\d+>(?:<:[a-z0-9_]+:\d+>)*\s+\*\*(?<name>[^*]+)\*\*\s+(?<quality>[\d.]+%)
```

### Extraction Mapping
- `id`: `G7UM0G` (6-character uppercase alphanumeric code)
- `rarity`: `mythic` (extracted from the first custom Discord emote `<:mythic:416520808501084162>`)
- `name`: `Culling Scythe` (enclosed within double asterisks `**...**`)
- `quality`: `89.5%` (percentage stat at line end)

---

## 3. Weapon Rarity Tier Ranking & Sorting

To display best-in-slot items first, weapons are sorted hierarchically:
1. **Rarity Rank Descending**:
   - `fabled`: 7
   - `legendary`: 6
   - `mythic`: 5
   - `epic`: 4
   - `rare`: 3
   - `uncommon`: 2
   - `common`: 1
   - `unknown`: 0
2. **Quality Percentage Descending**:
   - `89.5%` → 89.5
   - `68.6%` → 68.6

### Display Format
`[MYTHIC] Culling Scythe (89.5%) - G7UM0G`

---

## 4. Multi-Page Upsert Strategy

When players have multiple weapon pages (e.g. 15 weapons per page across 5 pages):
- Each weapon `Id` serves as the primary key.
- Merging algorithm:
  - If weapon ID exists in `inventory.json`: update `Name`, `Rarity`, `Quality`, and `LastSeen`.
  - If weapon ID does not exist: append new `WeaponItem` to the collection.
- Never clears or truncates existing weapons when a new page is synced.
- Provides a dedicated "🗑️ Xóa Kho" button with confirmation prompt when the user explicitly desires a fresh start.
