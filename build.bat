@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe

echo [1/3] Compiling NetCpuRamDeskBand.dll...
"%CSC%" /nologo /target:library /optimize+ /platform:x64 /out:"%~dp0NetCpuRamDeskBand.dll" ^
    "%~dp0AssemblyInfo.cs" "%~dp0ComInterfaces.cs" "%~dp0DeskBandControl.cs" "%~dp0NetCpuRamDeskBand.cs" ^
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll
if errorlevel 1 exit /b 1

echo [2/3] Compiling ShowDeskBand.exe...
"%CSC%" /nologo /target:winexe /optimize+ /platform:x64 /out:"%~dp0ShowDeskBand.exe" "%~dp0ShowDeskBand.cs"
if errorlevel 1 exit /b 1

if exist "%ISCC%" (
    echo [3/3] Compiling standalone installer...
    "%ISCC%" "%~dp0installer\NetCpuRamDeskBand.iss"
) else (
    echo [3/3] Inno Setup 6 not found; skipping installer compilation.
)

echo Done.
