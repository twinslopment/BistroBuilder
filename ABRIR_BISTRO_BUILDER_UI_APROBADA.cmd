@echo off
setlocal
set "BB_APPROVED_VERSION="
set "BB_INSTALLED_VERSION="
set /p BB_APPROVED_VERSION=<"%~dp0Tools\UIVisualMigration\ApprovedVersion.txt"
if not defined BB_APPROVED_VERSION goto :missing

set "BB_APPROVED_BUILD=%~dp0Builds\BistroBuilder_EditorV2_%BB_APPROVED_VERSION%"
if not exist "%BB_APPROVED_BUILD%\BistroBuilder.exe" goto :missing
if not exist "%BB_APPROVED_BUILD%\BistroBuilder_Data\data.unity3d" goto :missing
if not exist "%BB_APPROVED_BUILD%\approved-release.txt" goto :missing
set /p BB_INSTALLED_VERSION=<"%BB_APPROVED_BUILD%\approved-release.txt"
if not "%BB_INSTALLED_VERSION%"=="%BB_APPROVED_VERSION%" goto :missing

pushd "%BB_APPROVED_BUILD%" || goto :missing
start "" "%BB_APPROVED_BUILD%\BistroBuilder.exe" %*
set "BB_LAUNCH_RESULT=%ERRORLEVEL%"
popd
exit /b %BB_LAUNCH_RESULT%

:missing
echo No se encuentra la version aprobada de Bistro Builder.
echo Compila desde la raiz con Tools\UIVisualMigration\BuildApprovedPreview.ps1
pause
exit /b 1
