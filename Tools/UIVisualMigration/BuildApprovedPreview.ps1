[CmdletBinding()]
param(
    [switch]$RunQa,
    [switch]$NeighborhoodQa,
    [switch]$VerifyOnly,
    [string]$UnityPath = 'C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Unity.exe'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($NeighborhoodQa) { $RunQa = $true }
$taskRepo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$taskProject = Join-Path $taskRepo 'Integration/ApprovedEditorV2/UnityProject'
$taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_TilosClima_20261130'
$taskEvidence = Join-Path $taskRepo 'output/EditorV2Publication'
New-Item -ItemType Directory -Path $taskEvidence -Force | Out-Null
$taskScene = Join-Path $taskProject 'Assets/UIReviewSnapshot/Prototype_Restaurant.unity'
$taskExpectedScene = '6A30BAE258C21D638D09C972051584B52514A359E55B700DADD7D3D22B556CF4'
if ((Get-FileHash -LiteralPath $taskScene -Algorithm SHA256).Hash -ne $taskExpectedScene) {
    throw 'The approved review scene changed; do not substitute the working scene.'
}
foreach ($taskRelative in @(
    'Assets/Scripts/Presentation/Opening/BistroBuilderNewGameOpeningPlayerScreen.Ivory.cs',
    'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.EditModeChromeV2.cs',
    'Assets/Scripts/Presentation/Restaurant/EditMode/EditorV2/BistroBuilderConstructionEffects.Laminar.cs',
    'Packages/manifest.json', 'Packages/packages-lock.json', 'ProjectSettings/ProjectVersion.txt'
)) {
    if (!(Test-Path -LiteralPath (Join-Path $taskProject $taskRelative))) { throw "Incomplete approved project: $taskRelative" }
}
if (!(Get-Content -LiteralPath (Join-Path $taskProject 'ProjectSettings/ProjectVersion.txt') -Raw).Contains('6000.3.19f1')) {
    throw 'Use the approved Unity version 6000.3.19f1.'
}
if ($VerifyOnly) { Write-Output 'APPROVED_PROJECT_PREFLIGHT=PASS'; return }
if (!(Test-Path -LiteralPath $UnityPath)) { throw 'Unity not found. Supply -UnityPath with the installed 6000.3.19f1 editor.' }
$taskPayloads = Join-Path $taskRepo 'output/UIVisualMigration/2026-11-16/EditorReference/mesh-recovery/direct'
New-Item -ItemType Directory -Path $taskPayloads -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $taskRepo 'Tools/EditorV2/GeometryPayloads') -Filter '*.json' -File | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $taskPayloads $_.Name) -Force
}
$taskBuildReport = Join-Path $taskBuild 'build-report.json'
$taskPreserved = @()
$taskBackup = Join-Path $taskRepo ('Temp/EditorV2Publication/authoring-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskBackup -Force | Out-Null
foreach ($taskRelative in @('ProjectSettings/ProjectSettings.asset', 'Assets/Resources/BistroBuilder/Neighborhood/Barrio de los Tilos.prefab')) {
    $taskOriginal = Join-Path $taskProject $taskRelative
    $taskBackupFile = Join-Path $taskBackup ([IO.Path]::GetFileName($taskRelative))
    Copy-Item -LiteralPath $taskOriginal -Destination $taskBackupFile
    $taskPreserved += [pscustomobject]@{Path=$taskOriginal; Backup=$taskBackupFile; Hash=(Get-FileHash -LiteralPath $taskOriginal -Algorithm SHA256).Hash}
}
$taskStarted = [DateTime]::UtcNow
$taskBuildLog = Join-Path $taskEvidence 'build-approved-preview.log'
$taskArgs = @('-batchmode', '-projectPath', ('"'+$taskProject+'"'), '-executeMethod',
    'BistroBuilderApprovedPreviewBuild.Run', '--bb-approved-scene-snapshot', '-logFile', ('"'+$taskBuildLog+'"'))
try {
$taskProcess = Start-Process -FilePath $UnityPath -ArgumentList $taskArgs -WorkingDirectory $taskProject -WindowStyle Hidden -PassThru
[void]$taskProcess.Handle
$taskProcess.WaitForExit()
if ($taskProcess.ExitCode -ne 0) { throw "Unity build failed: $($taskProcess.ExitCode). See $taskBuildLog" }
if (!(Test-Path -LiteralPath $taskBuildReport) -or (Get-Item -LiteralPath $taskBuildReport).LastWriteTimeUtc -lt $taskStarted) {
    throw 'Unity returned without a fresh build report.'
}
$taskReport = Get-Content -LiteralPath $taskBuildReport -Raw | ConvertFrom-Json
if (!$taskReport.success -or $taskReport.errors -ne 0) { throw 'The current build report contains errors.' }
if ((Get-FileHash -LiteralPath $taskScene -Algorithm SHA256).Hash -ne $taskExpectedScene) { throw 'Build modified the approved scene.' }
Write-Output 'APPROVED_BUILD=PASS'
} finally {
    # The existing builder bakes a player prefab and sets its isolated product name.
    # Preserve the author's scene references and Play settings in the source tree.
    foreach ($taskEntry in $taskPreserved) {
        if (!(Test-Path -LiteralPath $taskEntry.Path) -or (Get-FileHash -LiteralPath $taskEntry.Path -Algorithm SHA256).Hash -ne $taskEntry.Hash) {
            Copy-Item -LiteralPath $taskEntry.Backup -Destination $taskEntry.Path -Force
        }
        if ((Get-FileHash -LiteralPath $taskEntry.Path -Algorithm SHA256).Hash -ne $taskEntry.Hash) { throw 'Could not restore the preserved authoring file.' }
    }
}
if ($RunQa) {
    $taskQaStarted = [DateTime]::UtcNow
    $taskQaArgs = @('--bb-approved-startup-qa', '--bb-hud-qa', '--bb-personal-qa', '--bb-carta-qa',
        '--bb-qa-output', ('"'+$taskEvidence+'"'), '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
        '-logFile', ('"'+(Join-Path $taskEvidence 'player-approved-preview.log')+'"'))
    if ($NeighborhoodQa) { $taskQaArgs += @('--bb-neighborhood-qa', '-popupwindow') }
    $taskPlayer = Start-Process -FilePath (Join-Path $taskBuild 'BistroBuilder.exe') -ArgumentList $taskQaArgs -WorkingDirectory $taskBuild -WindowStyle Hidden -PassThru
    [void]$taskPlayer.Handle
    $taskPlayer.WaitForExit()
    if ($taskPlayer.ExitCode -ne 0) { throw "Startup QA failed: $($taskPlayer.ExitCode)" }
    $taskQaReport = Join-Path $taskEvidence 'startup-report.json'
    if (!(Test-Path -LiteralPath $taskQaReport) -or (Get-Item -LiteralPath $taskQaReport).LastWriteTimeUtc -lt $taskQaStarted) {
        throw 'Startup QA did not write a fresh report.'
    }
    if (!(Get-Content -LiteralPath $taskQaReport -Raw | ConvertFrom-Json).success) { throw 'Startup QA reported failure.' }
    Write-Output 'IVORY_AND_EDITOR_STARTUP_QA=PASS'
}
