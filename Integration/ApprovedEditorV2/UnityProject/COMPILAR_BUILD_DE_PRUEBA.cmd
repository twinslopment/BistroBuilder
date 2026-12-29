@echo off
setlocal
set "PROJECT=%~dp0"
if "%PROJECT:~-1%"=="\" set "PROJECT=%PROJECT:~0,-1%"
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.3.19f1\Editor\Unity.exe"
set "LOG=%PROJECT%\Logs\bb_waiterservice_previewbuild.log"
if not exist "%PROJECT%\Logs" mkdir "%PROJECT%\Logs"
echo Compilando una build de prueba del juego con el camarero instalado...
echo Esto puede tardar varios minutos. No cierres esta ventana.
"%UNITY%" -batchmode -quit -projectPath "%PROJECT%" -executeMethod BistroBuilderWaiterServicePreviewBuild.Run -logFile "%LOG%"
echo.
echo Terminado. Codigo de salida: %ERRORLEVEL%
echo Log completo en: %LOG%
echo.
echo Si todo fue bien, encontraras el juego en:
echo %PROJECT%\..\..\..\Builds\BistroBuilder_Camarero_0.28.60\BistroBuilderWaiterPreview.exe
echo (ruta real: C:\Users\mruperez\ProyectoBB\BB_EditorV2\Builds\BistroBuilder_Camarero_0.28.60\)
echo.
pause
