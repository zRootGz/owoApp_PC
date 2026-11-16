# Research: OwO Stream Deck (Windows Forms .NET 8.0)

This document consolidates technical investigations, architectural choices, and best practices for implementing OwO Stream Deck on Windows using C# and Windows Forms (.NET 8.0).

---

## 1. Non-Activating Always-On-Top Window (FR-001, FR-006)

### Decision
Use a standard Windows Form with `TopMost = true`, override `CreateParams` to set the extended window style `WS_EX_NOACTIVATE (0x08000000)`, and handle dragging via mouse event tracking or sending `WM_NCLBUTTONDOWN (0x00A1)` with `HT_CAPTION (0x2)` through Win32 P/Invoke.

### Rationale
- Setting `TopMost = true` ensures the form stays permanently above Discord and other regular desktop windows.
- In Win32, clicking on a standard window sends a `WM_ACTIVATE` / `WM_MOUSEACTIVATE` message, causing Windows to transfer keyboard focus from the previous window (Discord) to the clicked form.
- By injecting `WS_EX_NOACTIVATE = 0x08000000` into `CreateParams.ExStyle`, the OS allows mouse click events to trigger control actions (such as `Button.Click`) without activating the form or stealing keyboard focus from Discord's active chat box.
- To enable smooth window dragging without a standard bulky OS title bar, handling `MouseDown` on the header panel and invoking `ReleaseCapture()` + `SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0)` provides fluid native dragging without changing focus.

### Alternatives Considered
- *Native WinForms ShowWithoutActivation*: Overriding `ShowWithoutActivation => true` only prevents activation on initial launch, but clicking buttons still steals focus unless `WS_EX_NOACTIVATE` is set in `CreateParams`.
- *Global Keyboard Hook (Low-Level Hook)*: Capturing global hotkeys would not provide a visual UI overlay or mouse-driven button deck.
- *WPF / Electron*: Substantially heavier memory footprint (100MB+ for Electron vs <25MB for native WinForms), and WPF requires complex HwndSource interop to achieve `WS_EX_NOACTIVATE`.

---

## 2. Discord Window Detection & Safe Dispatch (FR-016 & Edge Cases)

### Decision
Implement a `DiscordService` utilizing Windows P/Invoke (`user32.dll`) to detect running Discord processes and locate the top-level Discord window handle (`MainWindowHandle` or `EnumWindows`), verify whether Discord is open, and use `SetForegroundWindow` if necessary to ensure input lands strictly in Discord. If Discord is not detected, update the form's Status Label with a clear warning and cancel the command dispatch.

### Rationale
- Users might click a Stream Deck button while Discord is minimized, closed, or when an unrelated app (e.g., browser or IDE) is currently active.
- Unconditionally sending keystrokes into whatever window has focus could cause unintended input into code editors or documents.
- Querying `Process.GetProcessesByName("Discord")` or inspecting top-level windows ensures the target process is valid.
- If Discord is found, `SetForegroundWindow(discordHwnd)` ensures Discord is active to receive the paste command. If Discord is not found, showing "Cảnh báo: Không tìm thấy Discord!" on the status bar prevents unintended key emissions.

### Alternatives Considered
- *Sending input blind without checking*: Dangerous; keystrokes would be typed into whatever window currently has focus.
- *Discord API / Bot Token*: Explicitly prohibited by the user's non-invasive overlay requirement (FR-004) to avoid account bans and API limits.

---

## 3. IME-Immune Command Injection (Unikey/EVKey Safe) (FR-005, FR-007)

### Decision
Inject commands using the system clipboard: copy the raw command string to the Windows Clipboard (`Clipboard.SetText(command)`), followed by sending `^v{ENTER}` (Ctrl+V and Enter) using `SendKeys.SendWait`, with a small jittered delay (30ms - 80ms) between focus verification, clipboard setting, and key submission.

### Rationale
- In Vietnam, users predominantly run Unikey or EVKey in Telex or VNI mode with keyboard hooks.
- If simulated character-by-character typing (`SendInput` or `SendKeys` with "owoh") is used, Unikey's engine intercepts the sequence: `o` + `w` turns into `ơ`, or vowels get combined/deleted, breaking the OwO bot command.
- Using clipboard paste (`Ctrl+V`) inserts the entire string as a single raw Unicode block. Vietnamese IME hooks do not decompose or intercept pasted clipboard text.
- Adding a minor delay (30ms to 80ms) via `Random` avoids race conditions where Discord's Electron-based input handler has not finished processing the window focus before the paste message arrives.

### Alternatives Considered
- *Character-by-character SendInput with scan codes*: Intercepted and modified by Unikey when Telex is active.
- *WM_CHAR or EM_REPLACESEL message injection*: Discord runs on Chromium/Electron, which uses an off-screen rendered canvas and does not expose a standard Win32 `EDIT` control window handle for child controls. Clipboard paste is the only universally reliable cross-process injection method for Chromium windows.

---

## 4. Cooldown Timers & Combo Execution (FR-008 -> FR-012)

### Decision
Implement an asynchronous `CooldownManager` utilizing `CancellationTokenSource` and `Task.Delay`.
- Each button click initiates an async cooldown loop that updates the button's text (e.g., `Hunt (14s)`) once per second, dims its appearance, and disables it.
- The "Combo Hunt+Battle" button dispatches `owoh`, performs an `await Task.Delay(1200, token)`, dispatches `owob`, and then initiates its 15s cooldown.
- A central collection of active `CancellationTokenSource` instances is maintained. When "Reset All Cooldowns" is clicked, calling `Cancel()` on all active tokens immediately interrupts all countdowns and delays, restoring all buttons to the ready state.

### Rationale
- Using non-blocking `async/await` with `Task.Delay` prevents UI thread freeze without requiring multiple background thread timer components.
- Using `CancellationTokenSource` allows instantaneous cancellation of the 1.2s delay or the 300s countdown with zero latency when "Reset All Cooldowns" is pressed.
- Thread-safe updates are dispatched back to the UI thread via `Control.BeginInvoke` or standard async context.

### Alternatives Considered
- *System.Windows.Forms.Timer per button*: Creates unnecessary UI timer handles and becomes cumbersome to coordinate for multi-step combo delays and instant global resets.
- *BackgroundWorker / Thread.Sleep*: Blocks worker threads and complicates cancellation compared to modern `Task` + `CancellationToken`.

---

## 5. Decoupled Dynamic UI & Discord Dark Mode Styling (FR-013, FR-014, FR-015)

### Decision
- Store all command button metadata in a standalone `commands.json` file in the application directory. On startup, deserialize it with `System.Text.Json`. If missing, automatically generate a default `commands.json` with all 15 default commands across the 3 groups.
- The UI dynamically iterates over groups and buttons, creating styled `Button` controls arranged inside group containers (`FlowLayoutPanel` / `TableLayoutPanel`).
- Apply a dedicated `DarkTheme` color palette:
  - Form Background: `#313338` (Discord primary background)
  - Group Container: `#2B2D31` (Discord card background)
  - Primary / Combo Button: `#5865F2` (Discord Blurple)
  - Standard Button: `#383A40` (Discord dark button)
  - Cooldown / Disabled Button: `#1E1F22` (Discord deep dark background) with text `#949BA4` (Discord muted text)
  - Text Font: `Segoe UI`, 9pt - 10pt Bold / Regular, `#FFFFFF` for normal state.

### Rationale
- Decoupling configuration from UI layout allows users to tweak command text or cooldowns without recompiling the executable.
- Dynamically generating the UI ensures zero layout bugs when buttons or groups are added, removed, or reordered.
- The color scheme matches modern Discord desktop clients, providing a visually native look when placed side-by-side.

### Alternatives Considered
- *Hardcoding buttons in the Form Designer*: Difficult to maintain, prevents user customization, violates FR-015.
- *XML or INI configuration*: JSON is natively supported in .NET with high performance (`System.Text.Json`) and is easily editable.
