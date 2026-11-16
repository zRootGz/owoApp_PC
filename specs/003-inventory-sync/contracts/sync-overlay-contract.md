# UI Contract: Sync Confirmation Overlay (003-inventory-sync)

This document defines the layout specifications, visual styles, and interaction contracts for the in-app confirmation overlay used during Pre-Action Synchronization.

---

## 1. Visual Geometry & Surface

- **Location**: Floats over the center of `_contentPanel` (or fills the content panel).
- **Background**: Translucent or dark solid panel (`#1E1F22`, Border: `#383A40` 1px).
- **Size**: Width: 330px, Height: 210px.
- **Header**:
  - Icon: 📋
  - Title: `Xác nhận & Đồng bộ Kho`
  - Font: `Segoe UI`, 10pt Bold, ForeColor: `#FFFFFF`
- **Body Message**:
  - Text:
    ```text
    Đã gửi lệnh kiểm tra trước ({PreCheckCommand}) vào Discord!
    👉 Hãy copy kết quả từ Discord (Ctrl + C) để đồng bộ kho trước khi thực hiện '{OriginalCommand}'.
    ```
  - Font: `Segoe UI`, 8.5pt Regular, ForeColor: `#DBDEE1`.

---

## 2. Action Buttons

| Button | Label | Style | Color | Action |
|---|---|---|---|---|
| **Primary** | `📋 Đã Copy - Cập nhật & Chạy` | Bold | `#5865F2` (Blurple) | Parse clipboard -> update `inventory.json` -> execute original command |
| **Secondary** | `⚡ Bỏ qua & Chạy luôn` | Regular | `#383A40` (Dark Gray) | Skip clipboard sync -> execute original command |
| **Cancel** | `✕ Hủy bỏ lệnh` | Regular | `#DA373C` (Danger Red) | Abort original command, dismiss overlay |

---

## 3. Interaction Flow

```text
User Clicks "Sell All"
        │
        ▼
PreCheckCommand ("owozoo") sent to Discord
        │
        ▼
SyncConfirmationOverlay appears in MainForm
        │
        ├─► [Đã Copy - Cập nhật & Chạy] ──► Parse Clipboard ──► Update inventory.json ──► Send "owosell all"
        ├─► [Bỏ qua & Chạy luôn] ───────────────────────────────────────────────────────► Send "owosell all"
        └─► [Hủy bỏ lệnh] ──────────────────────────────────────────────────────────────► Do Nothing (Abort)
```
