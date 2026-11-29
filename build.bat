@echo off
setlocal
cd /d "%~dp0"
echo === Addon yt-dlp (YouTube e SoundCloud) para o Azul Groove Music ===
echo.
where dotnet >nul 2>nul
if errorlevel 1 goto nodotnet
dotnet publish AzulGrooveAddon-YtDlp.csproj -c Release -o publish
if errorlevel 1 goto falhou
echo.
echo Pronto! O arquivo esta em: %~dp0publish\AzulGrooveAddon-YtDlp.exe
echo.
echo Agora anexe esse .exe e o manifest.json ao Release do GitHub.
echo.
pause
exit /b 0

:nodotnet
echo.
echo O .NET SDK 8 nao foi encontrado. Instale em https://dotnet.microsoft.com/download e rode de novo.
pause
exit /b 1

:falhou
echo.
echo Falha ao compilar. Copie o texto acima e mande para o suporte.
pause
exit /b 1
