# Net & CPU/RAM Meter (Windows 10 Native Taskbar DeskBand)

A tiny, ultra-lightweight **native Windows 10 Taskbar DeskBand (`IDeskBand2` COM toolbar)** that integrates directly **inside** the Windows 10 taskbar — not a floating overlay — showing live **upload/download network speed**, **CPU %**, and **RAM %**.

## Features

- **True Taskbar Integration (`IDeskBand2`):** Hosted directly inside `explorer.exe` as a native toolbar (same API used by classic NetSpeedMonitor). Explorer automatically reserves space, handles auto-hide/fullscreen, and reloads the band on restart.
- **Composited Transparency:** Renders premultiplied 32-bit ARGB pixels over Windows 10's dark, light, acrylic, or accent taskbar (with automatic solid fallback when composition is off).
- **Near-Zero Overhead:**
  - Network speeds polled via zero-allocation Win32 `GetIfEntry2` (`MIB_IF_ROW2`, 64-bit counters) with a 15s adapter cache.
  - CPU % via `GetSystemTimes`, RAM % via `GlobalMemoryStatusEx` (highlights red at ≥85%).
  - Cached fonts, formats, and pixel buffers; lazy tooltip updates on hover.
- **Built-in Controls:**
  - **Double-click** to open Task Manager.
  - **Right-click** inside the taskbar menu to switch **Units** (`Bytes` / `Bits`), **Refresh rate** (`1s` / `2s` / `3s`), **Reset Session Totals**, or **Open Task Manager**.
  - **DPI-aware** scaling and preferences saved in `HKCU\Software\NetCpuRamDeskBand`.

## Stress Test Benchmarks (Simulated Explorer Host)

Tested via `StressTest.cs` (`25 PASSED, 0 FAILED`):

| Metric | Result |
| --- | --- |
| Live polling CPU (5s loop) | `0.016s` (`0.31%` of 1 core / `0.08%` total across 4 cores) |
| 500 composited paints | `765.7 ms` (`1.53 ms/paint`) |
| 200 solid paints | `547.8 ms` (`2.74 ms/paint`) |
| 25× full create/site/paint/close reload cycles | `GDI = 0`, `USER = 0`, `Managed = +0.1 KB` |

## Compatibility

- **Windows 10 (64-bit)** — DeskBands are supported natively. *(Microsoft removed DeskBands in Windows 11.)*

## Build from Source

Requires only built-in **.NET Framework 4.x (`csc.exe`)** on Windows (and optional [Inno Setup 6](https://jrsoftware.org/isinfo.php) to build the installer):

```bat
build.bat
```

## Run Stress Tests

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:exe /optimize+ /platform:x64 /out:StressTest.exe StressTest.cs /reference:NetCpuRamDeskBand.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll
StressTest.exe
```

## Install / Uninstall

1. Run `NetCpuRamDeskBand-Setup-1.0.0.exe` (requests admin once to register the COM DLL with Windows Explorer).
2. It automatically registers `CATID_DeskBand` and invokes `ShowDeskBand.exe show`. *(If it doesn't appear immediately, right-click the taskbar → **Toolbars** → **Net & CPU/RAM Monitor**.)*
3. Uninstall anytime from Windows *Apps & Features*.

## Files

- `ComInterfaces.cs` — Windows Shell COM interfaces (`IDeskBand2`, `IObjectWithSite`, `IInputObject`, `IPersistStream`, `IContextMenu`)
- `DeskBandControl.cs` — Native WinForms control, low-overhead polling, composited ARGB rendering
- `NetCpuRamDeskBand.cs` — COM DeskBand class and registration hooks
- `ShowDeskBand.cs` — `ITrayDeskBand` helper to show/hide the toolbar programmatically
- `StressTest.cs` — Isolated COM, rendering, resize, polling, and 25× reload leak test harness
- `installer/NetCpuRamDeskBand.iss` — Inno Setup 6 standalone installer script
- `build.bat` — One-click build script
