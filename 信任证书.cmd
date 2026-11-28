@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist "系统小工具.exe" (echo 找不到 系统小工具.exe & pause & exit /b 1)
echo 将以管理员权限把 Aegis 的签名证书加入本机受信任根...
powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%cd%\系统小工具.exe' -ArgumentList '--trust-cert' -Verb RunAs"
pause
