@echo off
chcp 65001 >nul
echo === Addon yt-dlp (YouTube / SoundCloud) para o Azul Groove Music ===
dotnet publish AzulGrooveAddon-YtDlp.csproj -c Release -o publish
if errorlevel 1 (
  echo.
  echo Falha ao compilar.
  pause
  exit /b 1
)
echo.
echo Pronto: publish\AzulGrooveAddon-YtDlp.exe
echo.
echo Para publicar o addon do YouTube no GitHub:
echo   1. Crie um repositório (ex.: Azul-Groove-Addon-YouTube).
echo   2. Crie um Release (ex.: v1.0.0) e anexe DOIS arquivos:
echo        - manifest.json   (use manifests\youtube.manifest.json, renomeado para manifest.json)
echo        - AzulGrooveAddon-YtDlp.exe   (de publish\)
echo   3. No app: Configurações ^> Addons ^> cole github.com/SEU_USUARIO/Azul-Groove-Addon-YouTube
echo.
pause
