# Quickstart & Verification Guide: Team Manager (002-team-manager)

This guide documents how to build, test, and validate the Team Manager feature against the acceptance criteria defined in [spec.md](./spec.md).

---

## 1. Prerequisites

- Windows 10/11 64-bit
- .NET 8.0 SDK
- Official Discord Desktop Client running with a bot test channel active

---

## 2. Build & Execution

From the workspace root directory (`d:\Downloads\owoUI`):

```powershell
dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj
dotnet run --project src/OwOStreamDeck/OwOStreamDeck.csproj
```

---

## 3. Validation Scenarios

### Scenario 1: Tab Switching & State Preservation (FR-001, FR-002)
1. Start `OwOStreamDeck`.
2. On the `🎮 Lệnh Nhanh` tab, click "Hunt" (15s cooldown begins).
3. Click the `👥 Quản lý Team` tab button.
4. **Expected Outcome**:
   - The body area instantly switches to the Team Manager panel without lag or flickering.
5. Click back to `🎮 Lệnh Nhanh`.
6. **Expected Outcome**:
   - The "Hunt" button is still actively counting down (e.g. `Hunt (11s)`), proving cooldown timers are preserved across tab switches.

### Scenario 2: Focus & Typing in Input Boxes (FR-016 & Focus Solution)
1. In the `👥 Quản lý Team` tab, click inside the "Tên thú" box of Slot 1 (Tanker).
2. Type `cow`.
3. Press Tab or click "Vũ khí" and type `104`.
4. **Expected Outcome**:
   - Text entry works cleanly without focus being rejected by `WS_EX_NOACTIVATE`.
   - Vietnamese IME (if active) types accurately without character distortion.

### Scenario 3: Deploy Team Sequence Execution (FR-005 -> FR-008)
1. Ensure Discord chat box is open.
2. In Slot 1, enter `cow` and weapon `104`.
3. In Slot 2, enter `wolf` without weapon.
4. Leave Slot 3 blank.
5. Click "🚀 Trang bị toàn bộ Team".
6. Observe Discord chat box:
   - Command 1: `owot add cow` + Enter sent immediately.
   - Wait exactly 1.5 seconds.
   - Command 2: `owo equip 104 cow` + Enter sent.
   - Wait exactly 1.5 seconds.
   - Command 3: `owot add wolf` + Enter sent.
   - Sequence ends (no weapon command sent for Slot 2, Slot 3 skipped).
7. **Expected Outcome**:
   - All 3 commands arrive sequentially in Discord spaced by 1.5 seconds.
   - Keyboard focus returns to Discord's chat box.

### Scenario 4: Presets Persistence (`teams.json`) (FR-010 -> FR-013)
1. Enter `lion` in Slot 1, `tiger` in Slot 2, and `bear` in Slot 3.
2. Type `Team Rừng Xanh` in the preset name or click "Lưu Đội hình".
3. Close the application.
4. Re-open the application and navigate to `👥 Quản lý Team`.
5. Select `Team Rừng Xanh` from the dropdown.
6. **Expected Outcome**:
   - The dropdown contains `Team Rừng Xanh`.
   - Selecting it immediately populates Slot 1 (`lion`), Slot 2 (`tiger`), Slot 3 (`bear`).

### Scenario 5: Quick Inspection Buttons (FR-014, FR-015)
1. In the `👥 Quản lý Team` tab, click "Xem Team".
2. **Expected Outcome**:
   - Discord receives `owot` + Enter.
   - The button enters a 5-second cooldown and dims.
   - Repeat for "Kho Vũ Khí" (`owow`) and "Kho Thú" (`owozoo`).
