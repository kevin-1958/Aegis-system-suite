@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist "系统小工具.exe" (echo 找不到 系统小工具.exe & pause & exit /b 1)
echo 将移除 Aegis 的签名证书信任...
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%cd%\系统小工具.exe' -ArgumentList '--untrust-cert' -Verb RunAs"
pause
