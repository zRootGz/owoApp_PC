# UI Contract: Team Manager Panel & Navigation (002-team-manager)

This document defines the layout specifications, controls, and event contracts for the Team Manager tab and custom Tab Bar.

---

## 1. Custom Tab Navigation Bar

- **Position**: Sits directly beneath the Top Header bar (Height: 32px, BackColor: `#1E1F22`).
- **Tab 1**: `🎮 Lệnh Nhanh` (Width: 160px, Height: 28px).
- **Tab 2**: `👥 Quản lý Team` (Width: 160px, Height: 28px).
- **Styling**:
  - Active Tab: BackColor `#383A40`, ForeColor `#FFFFFF`, Font: `Segoe UI`, 9pt Bold.
  - Inactive Tab: BackColor `#1E1F22`, ForeColor `#949BA4`, Font: `Segoe UI`, 9pt Regular.

---

## 2. Team Manager Panel Structure

```text
+--------------------------------------------------------+
| [Avatar] OwO Stream Deck     [Reset All]  [—]  [✕]     |  <- Header (38px)
+--------------------------------------------------------+
| [ 🎮 Lệnh Nhanh ]         [ 👥 Quản lý Team (Active) ] |  <- Tab Bar (32px)
+--------------------------------------------------------+
|  [ Xem Team ]      [ Kho Vũ Khí ]      [ Kho Thú ]     |  <- Quick Checks (30px)
+--------------------------------------------------------+
|  Đội hình: [ ComboBox Presets ▼ ]   [ Lưu Preset ]     |  <- Preset Bar (30px)
+--------------------------------------------------------+
|  🛡️ Slot 1: Tanker                                     |  <- Slot 1 Card (74px)
|  Tên thú: [ cow           ]  Vũ khí: [ 104         ]   |
+--------------------------------------------------------+
|  ⚔️ Slot 2: Damage                                     |  <- Slot 2 Card (74px)
|  Tên thú: [ wolf          ]  Vũ khí: [ 205         ]   |
+--------------------------------------------------------+
|  💚 Slot 3: Support                                    |  <- Slot 3 Card (74px)
|  Tên thú: [ cat           ]  Vũ khí: [             ]   |
+--------------------------------------------------------+
|  [        🚀 Trang bị toàn bộ Team (Deploy)         ]  |  <- Deploy Button (36px, #5865F2)
+--------------------------------------------------------+
| 🟢 Discord kết nối                              v1.0.0 |  <- Status Bar (26px)
+--------------------------------------------------------+
```

---

## 3. Control Specifications

### 3.1 Quick Inspection Row
- 3 buttons horizontally centered (`W = 98px`, `H = 30px`, `gap = 6px`):
  1. `Xem Team` (`owot`, 5s cooldown)
  2. `Kho Vũ Khí` (`owow`, 5s cooldown)
  3. `Kho Thú` (`owozoo`, 5s cooldown)

### 3.2 Preset Bar
- Label: `Đội hình:` (Width: 55px, `#949BA4`)
- ComboBox: `cmbPresets` (Width: 160px, Height: 26px, BackColor: `#1E1F22`, ForeColor: `#FFFFFF`)
- Button: `btnSavePreset` ("Lưu Đội hình", Width: 95px, Height: 26px, BackColor: `#5865F2`, ForeColor: `#FFFFFF`)

### 3.3 Slot Cards (3 identical cards stacked vertically)
- Card Container: Width: 320px, Height: 72px, BackColor: `#2B2D31`, Margin: `(0, 0, 0, 6)`
- Role Header: Font: 9pt Bold, ForeColor: `#DBDEE1`, Height: 18px
- Inputs Row:
  - Label: `Tên thú:` (Width: 55px)
  - TextBox: `txtAnimal` (Width: 95px, BackColor: `#1E1F22`, ForeColor: `#FFFFFF`, Border: Flat)
  - Label: `Vũ khí:` (Width: 48px)
  - TextBox: `txtWeapon` (Width: 78px, BackColor: `#1E1F22`, ForeColor: `#FFFFFF`, Border: Flat)

### 3.4 Deploy Button
- Button: `btnDeployTeam`
- Text: `🚀 Trang bị toàn bộ Team`
- Size: Width: 320px, Height: 36px, BackColor: `#5865F2`, Hover: `#4752C4`, ForeColor: `#FFFFFF`

---

## 4. Focus & Interaction Contract

1. When any `TextBox` (`txtAnimal`, `txtWeapon`) or `cmbPresets` receives `MouseDown` or `Enter`:
   - Win32 `SetForegroundWindow(MainForm.Handle)` is invoked.
   - The clicked control receives keyboard focus.
2. When `btnDeployTeam` or any Quick Inspection button is clicked:
   - Win32 `EnsureDiscordFocused(discordHwnd)` is invoked before pasting.
   - Focus is transferred immediately back to Discord.
