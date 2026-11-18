# Quickstart Validation: Full Zoo Recognition & Active Battle Team Sync

## Prerequisites
- Windows 10/11 with .NET 8 SDK installed.
- OwOStreamDeck project built and runnable from `src/OwOStreamDeck/`.
- Discord desktop client open.

---

## Scenario 1: Zoo Parsing with 000 Count & Animated Gem Tier
1. Open Discord or create a text buffer with:
   ```text
   <a:gem:123456789> <a:gcamel:987654321>⁰⁰¹ :question:⁰⁰⁰
   <:fabled:123456789> :unicorn:⁰⁰⁰
   ```
2. Press `Ctrl+C` to copy the text to clipboard.
3. Open `OwOStreamDeck`, switch to **👥 Quản lý Team**, and click **📥 Đồng bộ Clipboard**.
4. **Expected Result**:
   - Status bar displays: `✅ Đã đồng bộ thành công: 2 thú!`.
   - Open any "Tên thú" dropdown:
     - `gcamel` (bậc Gem) appears prioritized at the top of the dropdown list.
     - `unicorn` (số lượng 0) is listed and selectable.
     - `question` is NOT in the list.

---

## Scenario 2: Synchronize Active Team from `owot`
1. Copy the following snippet to clipboard:
   ```text
   🛡️ <@769557228189253683>'s Team
   1. <:common:123> **tiger2**
   2. <:rare:123> **whale** <:msythe:123> `G7UM0G`
   3. <:uncommon:123> **cow**
   ```
2. In `OwOStreamDeck`, click **📥 Đồng bộ Clipboard**.
3. **Expected Result**:
   - Status bar displays: `✅ Đã đồng bộ đội hình hiện tại (3 thú)!`.
   - Slot 1 shows: Tên thú = `tiger2`, Vũ khí = `[Trống]`.
   - Slot 2 shows: Tên thú = `whale`, Vũ khí = `[MYTHIC] Culling Scythe (89.5%) - G7UM0G`.
   - Slot 3 shows: Tên thú = `cow`, Vũ khí = `[Trống]`.

---

## Scenario 3: Per-Slot Quick Remove Button (`✕`)
1. With `tiger2` in Slot 1, click the small `✕` button on the top-right of Slot 1 card.
2. **Expected Result**:
   - The application dispatches `owo team remove tiger2` into Discord.
   - Slot 1 fields (Tên thú, Vũ khí) are cleared.
   - Status bar shows: `🟢 Đã gỡ tiger2 khỏi Slot 1!`.

---

## Scenario 4: Smart Team Clear (`🗑️ Gỡ Team cũ`)
1. Click **🗑️ Gỡ Team cũ**.
2. **Expected Result**:
   - The application reads the non-empty animals in the team.
   - Dispatches `owo team remove <pet>` for each animal sequentially with a 2.5-second pause between commands.
   - Status updates with live progress: `⏳ Gỡ thú... (1/2)`.
   - When finished, all slot inputs are cleared.
