@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo [PC Club] Сборка...
dotnet build "PCClubManager.WPF\PCClubManager.WPF.csproj" -c Debug -v minimal
if errorlevel 1 (
  echo.
  echo СБОРКА ЗАВЕРШИЛАСЬ С ОШИБКОЙ. Смотрите сообщения выше.
  pause
  exit /b 1
)

echo.
echo Готово: PCClubManager.WPF\bin\Debug\net8.0-windows\PCClubManager.WPF.exe
echo Лог старта при проблемах: %LOCALAPPDATA%\PCClubManager\startup.log
echo Для вывода в консоль: dotnet run --project PCClubManager.WPF\PCClubManager.WPF.csproj -c Debug
echo Запуск...
start "" "PCClubManager.WPF\bin\Debug\net8.0-windows\PCClubManager.WPF.exe"
exit /b 0
