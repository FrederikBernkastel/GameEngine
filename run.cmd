@echo off
rem Запуск движка (Sandbox) из корня репозитория. Двойной клик / ярлык.
cd /d "%~dp0"
dotnet run --project Sandbox -c Debug
if errorlevel 1 pause
