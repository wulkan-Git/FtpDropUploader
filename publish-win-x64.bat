@echo off
setlocal
cd /d "%~dp0"

dotnet restore
if errorlevel 1 goto :error

dotnet publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:PublishTrimmed=false
if errorlevel 1 goto :error

echo.
echo Готово. Папка публикации:
echo %CD%\bin\Release\net8.0-windows\win-x64\publish
pause
exit /b 0

:error
echo.
echo Ошибка сборки. Проверьте, установлен ли .NET 8 SDK.
pause
exit /b 1
