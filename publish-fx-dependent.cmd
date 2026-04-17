@echo off
chcp 65001 >nul
cd /d "%~dp0"

set OUT=dist\PCClubManager-fx-win-x64
echo [PC Club] Публикация framework-dependent (нужен установленный .NET Desktop Runtime 8 на целевом ПК).
echo Выход: %OUT%
echo Скачать runtime: https://dotnet.microsoft.com/download/dotnet/8.0
echo.

dotnet publish "PCClubManager.WPF\PCClubManager.WPF.csproj" ^
  -c Release ^
  -r win-x64 ^
  --self-contained false ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:DebugType=embedded ^
  -o "%OUT%"

if errorlevel 1 (
  echo ОШИБКА публикации.
  pause
  exit /b 1
)

echo.
echo Готово. Размер меньше, чем у portable; на другом ПК должен быть .NET 8 Desktop.
pause
exit /b 0
