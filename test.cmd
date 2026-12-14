@echo off
rem Прогон тестов.
cd /d "%~dp0"
dotnet test GameEngine.slnx
if errorlevel 1 pause
