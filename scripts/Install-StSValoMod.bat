@echo off
setlocal
chcp 65001 >nul
set "MOD_INSTALLER_PS1=%~dp0Install-StSValoMod.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -Command "& { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8; $code = [System.IO.File]::ReadAllText($env:MOD_INSTALLER_PS1, [System.Text.Encoding]::UTF8); & ([scriptblock]::Create($code)) }"
set "ERR=%ERRORLEVEL%"
echo.
pause
exit /b %ERR%
