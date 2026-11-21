# Quickstart & Verification Guide: Hands-Free Quality of Life (v1.2.0)

**Feature**: Hands-Free Quality of Life  
**Spec**: [specs/006-hands-free-qol/spec.md](file:///d:/Downloads/owoUI/specs/006-hands-free-qol/spec.md)  
**Date**: 2026-11-22

---

## 1. Prerequisites & Build

```powershell
# Build application in Debug/Release mode
dotnet build src/OwOStreamDeck/OwOStreamDeck.csproj --no-restore -p:NuGetAudit=false

# Run internal smoke tests
dotnet run --project src/OwOStreamDeck/OwOStreamDeck.csproj --no-build -- --test
```

---

## 2. Validation Scenarios

### Scenario 1: Global Hotkeys Background Dispatch (F1 & F2)
1. Launch `OwOStreamDeck.exe` with Discord running in background.
2. Focus another application (e.g., Chrome or Notepad).
3. Press `F1`:
   - Expected: OwO Stream Deck sends `owoh` followed by `owob` (Combo Hunt+Battle) to Discord.
   - On-screen Combo button enters 15s cooldown.
4. While cooldown is running (e.g. 10s remaining), press `F1` repeatedly:
   - Expected: No commands sent to Discord, countdown continues undisturbed.
5. Press `F2`:
   - Expected: Sends `owopray` to Discord, enters 300s cooldown.
6. Press `F2` again during cooldown:
   - Expected: Safely ignored.

### Scenario 2: Cooldown Audio Cue
1. Ensure the speaker icon on the title bar displays `🔊` (Audio ON).
2. Press `F1` or click "⚡ Combo Hunt+Battle [F1]".
3. Wait 15 seconds until countdown reaches 0:
   - Expected: Exactly when the timer hits 0 and the button returns to idle, a gentle Windows Asterisk chime plays.
4. Click the speaker icon to switch it to `🔇` (Muted).
5. Trigger Combo again and wait 15 seconds:
   - Expected: Timer hits 0 silently without any audio chime.
6. Trigger a non-primary button (e.g., Sell All, Sacrifice All, or Minigames):
   - Expected: Never plays audio chime, regardless of toggle state.

### Scenario 3: Mini / Compact Mode Transition
1. In the main window, click the `🗕` button on the title bar:
   - Expected:
     - Window shrinks to a compact bar of height `105px`.
     - Tab bar and status bar disappear.
     - Title bar changes title to "OwO Mini" and toggle icon switches to `🗖`.
     - A horizontal bar with two side-by-side buttons ("⚡ Combo [F1]" and "Pray [F2]") is displayed.
2. Click and drag the title bar:
   - Expected: Window drags smoothly to any corner of the screen.
3. Press `F1` or click the mini Combo button:
   - Expected: Countdown begins and displays on the mini button.
4. Click the `🗖` button on the title bar:
   - Expected:
     - Window smoothly expands back to normal size (`360x540`).
     - Tabs, groups, and status bar are restored completely.
     - The active countdown continues uninterrupted on the main farm card.
