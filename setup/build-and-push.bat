@echo off
title IRON PEAK GYM - Build ^& Push
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-and-push.ps1"
echo.
pause
