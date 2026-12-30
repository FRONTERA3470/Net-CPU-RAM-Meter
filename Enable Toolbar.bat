@echo off
"%~dp0ShowDeskBand.exe" show
if errorlevel 1 (
    echo If the toolbar did not appear automatically, right-click your taskbar -^> Toolbars -^> Net ^& CPU/RAM Monitor.
    pause
)
