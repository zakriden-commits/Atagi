@echo off
REM Atagi - build the WPF launcher into Builds\Launcher.
REM Requires .NET 8 SDK (https://dotnet.microsoft.com/download).
REM ASCII only on purpose: .bat files with Cyrillic break in cmd.exe.

setlocal
cd /d "%~dp0.."

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] dotnet SDK not found. Install .NET 8 SDK first:
    echo         https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

echo === Atagi launcher build ===
dotnet publish "Launcher\Atagi.Launcher.csproj" -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o "Builds\Launcher"
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed. See messages above.
    pause
    exit /b 1
)

echo.
echo Done: %CD%\Builds\Launcher\Atagi.Launcher.exe
echo Put it next to the game build (see docs\BUILD_AND_RUN.md, section 6).
start "" explorer "%CD%\Builds\Launcher"
pause
