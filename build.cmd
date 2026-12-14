@echo off
rem Сборка всего решения.
cd /d "%~dp0"
dotnet build GameEngine.slnx
if errorlevel 1 pause
