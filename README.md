# Game Input Lock

**Tired of your IME popping up mid-game?**

A lightweight, zero-residue Windows utility that locks your keyboard input to **US English** while gaming.

No matter how many times you press `Shift`, `Ctrl`, `Space`, `Ctrl+Space`, `Alt+Shift`, `Ctrl+Shift`, or `Win+Space` in-game, your IME (Chinese, Japanese, Korean, etc.) or alternate keyboard layouts won't accidentally pop up and interrupt your controls. When you're done playing, click **Restore Normal Input** (or simply close the app / reboot) to return to your previous input method immediately.

## Features

- **Never Deletes System Languages**: Does not modify your Windows language list (`Set-WinUserLanguageList`), so your installed language packs and IMEs remain completely untouched.
- **Zero Disk Residue (In-Memory Only)**: Holds your previous input profile in memory with no config or state files written to disk. Exiting, logging out, or rebooting always leaves your system in a normal state.
- **Zero In-Game Key Interference**: Never blocks or hooks `Shift`, `Ctrl`, or `Space`, so sprinting, crouching, and jumping work normally. Uses Windows Text Services Framework (TSF) session switching + foreground window hooks + a 45ms lightweight guard loop to immediately bounce back accidental IME/layout switches.
- **Built-In Live Monitor & Test Box**: Displays your active Windows keyboard layout in real time and includes a test field to verify that IME shortcuts stay locked.
- **Zero Dependencies**: Compiles into a single standalone `GameInputLock.exe` using the built-in Windows .NET Framework 4 compiler.

## Usage

1. Run `GameInputLock.exe`.
2. Click **Lock to US English (Click Before Gaming)**, then minimize to the system tray and launch your game.
3. After gaming, restore the window (or double-click the green `EN` tray icon) and click **Restore Normal Input (Unlock)**—or simply close the app—to immediately restore your original IME/layout.
4. If an elevated (Administrator) game occasionally bypasses the lock, click **Run as Admin** in the bottom-right corner.

## Building from Source

No Visual Studio or external SDK is required on Windows 10/11. Simply run:

```bat
build.bat
```

This invokes the built-in 64-bit .NET Framework compiler (`csc.exe`) to produce `GameInputLock.exe`.
