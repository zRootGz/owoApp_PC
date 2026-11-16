# UI Contract: OwO Stream Deck

This document defines the layout specifications, visual styles, color tokens, and event behavior for the OwO Stream Deck user interface.

---

## 1. Window Dimensions & Properties

- **Form Dimensions**: 360px (Width) x 520px (Height) (optimally scaled to comfortably fit 15 buttons across 3 groups without clutter).
- **Form Border Style**: `FormBorderStyle.None` (custom frameless modern window).
- **Start Position**: `FormStartPosition.Manual` or `CenterScreen`.
- **Top Most**: `TopMost = true`.
- **Extended Window Style**: `WS_EX_NOACTIVATE (0x08000000)` set in `CreateParams`.
- **Window Icon & Title**: "OwO Stream Deck" in Taskbar.

---

## 2. Color Palette (Discord Dark Mode)

| Element | Color Hex | Sample / Usage |
|---|---|---|
| Window Background | `#313338` | Primary surface background |
| Title / Header Bar | `#1E1F22` | Drag region, window controls, and top actions |
| Group Container Surface | `#2B2D31` | Cards/panels grouping buttons |
| Group Header Label | `#949BA4` / `#DBDEE1` | 9.5pt Bold Segoe UI |
| Primary Action Button | `#5865F2` | Blurple for Hunt, Battle, Combo H+B |
| Primary Button Hover | `#4752C4` | Active hover state |
| Standard Button | `#383A40` | Secondary buttons (Management, Utilities) |
| Standard Button Hover | `#4E5058` | Hover state for standard buttons |
| Cooldown / Disabled Button | `#1E1F22` | Muted dark background when on cooldown |
| Cooldown Text | `#949BA4` | Dimmed status text indicating seconds remaining |
| Normal Button Text | `#FFFFFF` | Crisp white typography |
| Reset Cooldowns Button | `#DA373C` | Discord Danger Red button in header |
| Reset Button Hover | `#A12828` | Hover state |
| Status Bar Background | `#1E1F22` | Bottom status bar |
| Status Text (Online) | `#57F287` | Discord Green: "🟢 Discord kết nối" |
| Status Text (Offline) | `#ED4245` | Discord Red: "🔴 Chưa tìm thấy Discord" |

---

## 3. Layout Structure

```text
+--------------------------------------------------------+
| [::] OwO Stream Deck       [Reset All]  [_]  [X]       |  <- Header / Drag Bar (36px, #1E1F22)
+--------------------------------------------------------+
|  🌾 Nhóm Farm chính                                    |  <- Group 1 Card (#2B2D31)
|  [ Hunt (15s) ]   [ Battle (15s) ]                     |
|  [        ⚡ Combo Hunt + Battle (15s)        ]         |
|  [ Pray (300s) ]  [ Curse (300s) ]                     |
|                                                        |
|  📦 Nhóm Quản lý & Kho đồ                              |  <- Group 2 Card (#2B2D31)
|  [ Zoo ]   [ Inventory ]   [ Cash ]                    |
|  [ Quest ] [ Checklist ]   [ Daily ]                   |
|                                                        |
|  ⚡ Nhóm Tiện ích nhanh                                 |  <- Group 3 Card (#2B2D31)
|  [ Sell All ]            [ Sacrifice All ]             |
|  [ Open Lootbox ]        [ Open Weapon Crate ]         |
+--------------------------------------------------------+
| 🟢 Discord kết nối                              v1.0.0 |  <- Status Bar (24px, #1E1F22)
+--------------------------------------------------------+
```

---

## 4. UI Interaction & Event Contracts

### 4.1 Window Dragging
- User presses left mouse button anywhere on the header bar (`MouseDown`).
- Application calls Win32 `ReleaseCapture()` and `SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0)` to initiate OS drag movement without transferring focus.

### 4.2 Button Click Event
1. Check if `DiscordService.IsDiscordRunning()` is true.
2. If false:
   - Update status bar to "🔴 Không tìm thấy Discord!".
   - Return immediately without dispatching keys.
3. If true:
   - Update status bar to "🟢 Đang gửi lệnh...".
   - Lock button immediately: `Button.Enabled = false`, text updated to `Label (Xs)`.
   - Start asynchronous dispatch & cooldown task.
   - Inject text to Discord via Clipboard + `SendKeys.SendWait("^v{ENTER}")`.
   - Update countdown every 1000ms.
   - When cooldown reaches 0, restore `Button.Enabled = true` and original label.

### 4.3 "Reset All Cooldowns" Click Event
1. Iterate over all active `CancellationTokenSource` instances and call `Cancel()`.
2. Clear active tokens collection.
3. Reset every button control to its original label, default color, and `Enabled = true`.
4. Update status bar message to "🟢 Đã mở khóa toàn bộ nút!".
