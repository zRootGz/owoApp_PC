# Quickstart & Verification Guide: OwO Stream Deck

This guide documents how to build, run, and validate the OwO Stream Deck application against the acceptance criteria defined in [spec.md](./spec.md).

---

## 1. Prerequisites

- **Operating System**: Windows 10 (Build 19041+) or Windows 11 64-bit
- **Runtime / SDK**: .NET 8.0 SDK (or compatible modern .NET SDK)
- **Target Application**: Discord Desktop Client for Windows
- **Input Engine (Optional Test)**: Unikey / EVKey active in Telex mode

---

## 2. Build & Execution

From the workspace root directory (`d:\Downloads\owoUI`):

### Build Solution
```powershell
dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj
```

### Run Application
```powershell
dotnet run --project src/OwOStreamDeck/OwOStreamDeck.csproj
```

---

## 3. End-to-End Validation Scenarios

### Scenario 1: Non-Activating Always-On-Top Window (FR-001, FR-006)
1. Open Discord desktop app and click into any chat text channel so the blinking cursor is active in the message input field.
2. Launch `OwOStreamDeck`.
3. Click and drag the top header bar of `OwOStreamDeck` around the screen.
4. **Expected Outcome**:
   - The overlay floats smoothly over Discord and other windows.
   - The blinking text cursor in Discord **never disappears** or loses focus when dragging or clicking on the overlay.

### Scenario 2: Discord Detection & Warning Status (FR-016)
1. Close Discord completely (ensure no `Discord.exe` process is running).
2. Click the "Hunt" button on `OwOStreamDeck`.
3. **Expected Outcome**:
   - The bottom status bar immediately updates to: `🔴 Chưa tìm thấy Discord!`.
   - No keystrokes or text are sent to arbitrary desktop windows.
   - The button does not lock into an erroneous cooldown.

### Scenario 3: Clean Command Dispatch with Unikey Active (FR-005, FR-007)
1. Start Discord and place the text cursor in a bot testing channel.
2. Enable Unikey with Telex typing mode and English/Vietnamese toggled to Vietnamese (`V`).
3. Click "Hunt".
4. **Expected Outcome**:
   - Discord's chat box receives exactly `owoh` and submits via Enter.
   - The letters are **not** corrupted into `ơ`, `o`, or missing characters.
   - The typing cursor remains inside Discord's input box ready for user typing.

### Scenario 4: Single Button Cooldown Countdown (FR-008, FR-009, FR-010)
1. Click the "Hunt" button (`cooldown_seconds: 15`).
2. **Expected Outcome**:
   - Button immediately disables (`Enabled = false`).
   - Button background switches to dark `#1E1F22` with muted gray text `#949BA4`.
   - Button text displays `Hunt (15s)`, decrementing every second: `14s`, `13s` ... `0s`.
   - At 0 seconds, the button automatically re-enables, changes back to `#5865F2`, and restores label `Hunt`.

### Scenario 5: Combo Hunt + Battle Sequence (FR-012)
1. Click the "⚡ Combo Hunt+Battle" button.
2. Observe Discord chat.
3. **Expected Outcome**:
   - `owoh` is immediately sent to Discord with Enter.
   - Exactly ~1.2 seconds later, `owob` is sent to Discord with Enter.
   - The Combo button enters a 15s cooldown.
   - Clicking the combo button during the 1.2s delay is safely ignored.

### Scenario 6: Reset All Cooldowns (FR-011)
1. Click "Hunt", "Battle", and "Pray" to put all three buttons into active cooldowns.
2. Click the red `[Reset All]` button in the top right of the header bar.
3. **Expected Outcome**:
   - All active countdowns stop immediately.
   - All three buttons return to `Enabled = true` and display their original labels.
   - Status bar reports `🟢 Đã mở khóa toàn bộ nút!`.

### Scenario 7: Dynamic Configuration via `commands.json` (FR-014, FR-015)
1. Close `OwOStreamDeck`.
2. Open `commands.json` in a text editor.
3. Add a new command button under `utility`:
   ```json
   {
     "id": "my_cookie",
     "label": "Cookie",
     "command_text": "owocookie",
     "cooldown_seconds": 60,
     "is_primary": false
   }
   ```
4. Start `OwOStreamDeck`.
5. **Expected Outcome**:
   - A new "Cookie" button is rendered dynamically in the "Tiện ích nhanh" group without requiring code changes or recompilation.
