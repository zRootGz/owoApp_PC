# Quickstart & Verification Guide: Smart Inventory Management & Stable Dropdowns

This guide documents how to build, test, and validate the Smart Inventory Management, Production OwO Parser & Stable Dropdowns feature against the acceptance criteria defined in [spec.md](./spec.md).

---

## 1. Prerequisites

- Windows 10/11 64-bit
- .NET 8.0 SDK
- Discord Desktop client running with an OwO bot test channel active

---

## 2. Build & Execution

From the workspace root directory (`d:\Downloads\owoUI`):

```powershell
dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj
dotnet run --project src/OwOStreamDeck/OwOStreamDeck.csproj
```

---

## 3. Validation Scenarios

### Scenario 1: Stable ComboBox Dropdown Interaction under `WS_EX_NOACTIVATE` (FR-004)
1. Launch `OwOStreamDeck`.
2. Switch to the `👥 Quản lý Team` tab.
3. Click the "Mã ID Vũ khí" dropdown for Slot 1.
4. **Expected Outcome**:
   - The dropdown list opens smoothly.
   - Moving the mouse across the dropdown items or scrolling the list does NOT cause the list to snap shut or collapse prematurely.
   - You can click an item or type custom text comfortably.
5. Click any command Button on the `🎮 Lệnh Nhanh` tab.
6. **Expected Outcome**:
   - Focus is NOT stolen from Discord.

### Scenario 2: Real-World OwO Weapon Sync & Multi-Page Upsert (FR-005, FR-006, FR-007)
1. In Discord, copy the exact output of `owow` (e.g. 15 items on page 1):
   ```text
   ## 🗡️ <@769557228189253683>'s Weapons
   **Weapon Filters:** `None`
   `G7UM0K` <:epic:416520722987614208><:ebow:535283614334844937><:rdstrike:1472824540554858629> **Bow** 68.6%
   `G7UM0J` <:rare:416520066629107712><:rstithe:1456101004549296262><:rswarm:1449614479561195533> **Soul Tithe** 46%
   `G7UM0G` <:mythic:416520808501084162><:msythe:618001308426960896><:mlifesteal:548729400078893057> **Culling Scythe** 89.5%
   ```
2. Switch to the `👥 Quản lý Team` tab and click "📥 Đồng bộ thủ công từ Clipboard".
3. **Expected Outcome**:
   - Status bar reports: `✅ Đã đồng bộ thành công: 3 vũ khí!`.
   - The weapon dropdown displays:
     - `[MYTHIC] Culling Scythe (89.5%) - G7UM0G`
     - `[EPIC] Bow (68.6%) - G7UM0K`
     - `[RARE] Soul Tithe (46%) - G7UM0J`
4. Now copy page 2 from Discord with new weapons (e.g. `G59KWY` Leeching Scythe 37.7%) and click "📥 Đồng bộ thủ công từ Clipboard" again.
5. **Expected Outcome**:
   - New weapon `[UNCOMMON] Leeching Scythe (37.7%) - G59KWY` is added.
   - All 3 weapons from page 1 remain intact in `inventory.json` (multi-page upsert).

### Scenario 3: Precision Equip Command Generation (FR-011)
1. In the `👥 Quản lý Team` tab, select `[MYTHIC] Culling Scythe (89.5%) - G7UM0G` in Slot 1.
2. Select or type `cow` in Slot 1 Animal name.
3. Click "🚀 Trang bị toàn bộ Team".
4. **Expected Outcome**:
   - Discord receives `owot add cow`.
   - Discord receives `owo equip G7UM0G cow` (transmitting strictly the 6-character ID `G7UM0G`).

### Scenario 4: Clear Inventory (FR-008)
1. On the `👥 Quản lý Team` tab, click "🗑️ Xóa Kho".
2. Confirm the prompt dialog.
3. **Expected Outcome**:
   - Weapons and items in `inventory.json` are cleared.
   - ComboBox dropdown lists reset to empty.

### Scenario 5: Pre-Check Trigger and Confirmation Overlay (FR-002, FR-003)
1. Click "Sell All" on the Stream Deck.
2. **Expected Outcome**:
   - Discord receives `owozoo` + Enter.
   - Overlay appears with 3 buttons: Update & Run, Skip & Run, Cancel.
   - `owosell all` is held until user decision.
