@echo off
chcp 1251 > nul
cd /d "%~dp0"
title Compile Atagi Local
echo Compiling gamemodes\atagi.pwn ...
echo.

if exist "qawno\pawncc.exe" (
    qawno\pawncc.exe gamemodes\atagi.pwn -iqawno\include -o"gamemodes\atagi.amx" -d3
    goto check
)

if exist "pawno\pawncc.exe" (
    pawno\pawncc.exe gamemodes\atagi.pwn -ipawno\include -o"gamemodes\atagi.amx" -d3
    goto check
)

echo [ERROR] pawncc.exe not found!
echo This compile.bat must be INSIDE your server folder (next to omp-server.exe),
echo where the qawno\ folder exists.
echo.
echo Alternative: open qawno\qawno.exe, press CTRL+O, open gamemodes\atagi.pwn, press F5.
pause
exit /b 1

:check
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo Compile finished WITH ERRORS - see above.
) else (
    echo.
    echo OK: gamemodes\atagi.amx created.
    echo Now double-click omp-server.exe to start your server.
)
pause
