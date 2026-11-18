# Quickstart Validation: Quick Actions Optimization, Command Expansions, and Realistic Team Sync

## Prerequisites
- Windows 10/11 with .NET 8 SDK installed.
- OwOStreamDeck project built and runnable from `src/OwOStreamDeck/`.
- Discord desktop client open.

---

## Scenario 1: Immediate Farming Execution (No Confirmation Overlay)
1. Open `OwOStreamDeck` on the **⚡ Lệnh Nhanh** (Quick Commands) tab.
2. Click **Bán Tất Cả** (`owosell all`).
3. **Expected Result**:
   - `owosell all` is sent immediately to Discord.
   - The button enters cooldown immediately.
   - NO `SyncConfirmationOverlay` appears.

---

## Scenario 2: Huntbot (Autohunt) & Minigames Command Groups
1. Open `OwOStreamDeck` on the **⚡ Lệnh Nhanh** tab.
2. Scroll down vertically using the mouse wheel (enabled by `AutoScroll = true`).
3. Verify the **Huntbot (Autohunt)** group is present with 6 buttons:
   - "Check Huntbot" (`owohb`, 5s)
   - "Claim Huntbot" (`owohb claim`, 5s)
   - "Start Huntbot (1000)" (`owohb 1000`, 10s)
   - "Up Efficiency" (`owohb upgrade eff 100`, 3s)
   - "Up Duration" (`owohb upgrade dur 100`, 3s)
   - "Up Gain" (`owohb upgrade gain 100`, 3s)
4. Verify the **Minigames** group is present with 7 buttons:
   - "Mines (100)", "Highlow (100)", "Đua Ốc Sên (100)", "Coinflip (100)", "Slots (100)", "Blackjack (100)", "Lottery (100)" all with 15s cooldown.
5. Click any button (e.g. "Check Huntbot"); verify `owohb` is sent to Discord and 5s cooldown starts.

---

## Scenario 3: Realistic Multi-line Team Sync from Discord (`owot`)
1. Copy the following real OwO team snippet to the Windows clipboard:
   ```text
   [1]  snowman
   Lvl 18 (49%) • HP 1200 • DMG 350 • DEF 150 • Weapon 39%G59KWX    54.2%
   [2]  tiger2
   Lvl 45 (12%) • HP 2000 • DMG 500 • DEF 250
   [3]  cow
   Lvl 30 (90%) • HP 2500 • DMG 150 • DEF 300 • Weapon G7UM0G    89.5%
   ```
2. Switch to the **👥 Quản lý Team** tab and click **📥 Đồng bộ Clipboard**.
3. **Expected Result**:
   - Status bar displays: `✅ Đã đồng bộ đội hình hiện tại (3 thú) thành công!`.
   - Slot 1 card: Tên thú = `snowman`, Vũ khí = `G59KWX`.
   - Slot 2 card: Tên thú = `tiger2`, Vũ khí = `[Trống]`.
   - Slot 3 card: Tên thú = `cow`, Vũ khí = `G7UM0G`.

---

## Scenario 4: Zoo Parsing with 000-Count & Animated Gem Emotes
1. Copy the following zoo snippet to clipboard:
   ```text
   <a:gem:123456789> <a:gcamel:987654321>⁰⁰¹ :question:⁰⁰⁰
   <:fabled:123456789> :unicorn:⁰⁰⁰
   ```
2. On **👥 Quản lý Team**, click **📥 Đồng bộ Clipboard**.
3. **Expected Result**:
   - Status bar displays: `✅ Đã đồng bộ thành công: 2 thú!`.
   - Dropdown list shows `[GEM] gcamel` at the top, `[FABLED] unicorn` with count 0 is selectable, and `question` is not present.

---

## Scenario 5: Per-Slot Quick Remove & Full Team Clear
1. On Slot 1 (containing `snowman`), click the small `✕` button at the top-right corner.
2. **Expected Result**:
   - `owo team remove snowman` is sent to Discord.
   - Slot 1 fields are cleared immediately.
3. Click **🗑️ Gỡ Team cũ**.
4. **Expected Result**:
   - The remaining active team pets (`tiger2`, `cow`) are removed sequentially with 2.5s (2500ms) delay.
   - When finished, all 3 slot cards are cleared and status indicates success.
