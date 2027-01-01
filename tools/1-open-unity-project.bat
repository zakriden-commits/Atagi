@echo off
REM Atagi - open the Unity project folder and Unity Hub.
REM ASCII only on purpose: .bat files with Cyrillic break in cmd.exe.

echo === Atagi ===
echo Opening Unity Hub and the project folder...

start "" "unityhub://" 2>nul
if errorlevel 1 start "" "Unity Hub.exe" 2>nul

start "" explorer "%~dp0..\UnityProject"

echo.
echo 1. In Unity Hub: Projects - Add - Add project from disk
echo 2. Pick the folder: UnityProject
echo 3. Open it, then use the top menu: Atagi - 1. Create Bootstrap scene
echo 4. Press Play
echo.
pause
