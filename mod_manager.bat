@echo off
chcp 65001 >nul
title Probably Stolen - Mod 管理器
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\mod-manager\server.ps1"
if errorlevel 1 pause
