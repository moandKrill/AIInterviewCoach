@echo off
:menu
cls
echo 1. Запустить сервер + проект
echo 2. Остановить сервер
echo 3. Выход
set /p choice="Выберите: "

if "%choice%"=="1" (
    start "Ollama" cmd /k ollama serve
    timeout 5
    dotnet run
    goto menu
)
if "%choice%"=="2" (
    taskkill /f /im ollama.exe
    goto menu
)
if "%choice%"=="3" exit