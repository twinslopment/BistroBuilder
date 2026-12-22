[CmdletBinding()]
param(
    [switch]$RunQa,
    [switch]$NeighborhoodQa,
    [switch]$EditorEffectsQa,
    [switch]$SurfaceFinishesQa,
    [switch]$ReferenceFinishesQa,
    [switch]$SageFinishesQa,
    [switch]$SlateFinishesQa,
    [switch]$OakFinishesQa,
    [switch]$KitchenDeliveriesQa,
    [switch]$SurfaceFinishesBuild,
    [switch]$DiningCameraBuild,
    [switch]$DiningCameraQa,
    [switch]$IvoryBuild,
    [switch]$IvoryQa,
    [switch]$IvoryFooterQa,
    [switch]$CatalogTicketsQa,
    [switch]$CatalogScrollQa,
    [switch]$CatalogQa,
    [switch]$NormalHudQa,
    [switch]$EditorPolishQa,
    [switch]$ManagementPolishQa,
    [switch]$LocalizationQa,
    [switch]$DiningTables,
    [switch]$DiningCollection,
    [switch]$StressBattery,
    [switch]$VerifyOnly,
    [switch]$PerimeterJoinsQa,
    [string]$UnityPath = 'C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Unity.exe'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($PerimeterJoinsQa -or $ReferenceFinishesQa -or $SageFinishesQa -or $SlateFinishesQa -or $OakFinishesQa -or $KitchenDeliveriesQa) { $RunQa = $true }
if ($SurfaceFinishesQa) { $SurfaceFinishesBuild = $true }
if ($IvoryQa) { $IvoryBuild = $RunQa = $true }
if ($IvoryFooterQa -or $CatalogTicketsQa -or $CatalogScrollQa) { $RunQa = $true }
if ($CatalogQa -or $NormalHudQa -or $EditorPolishQa -or $ManagementPolishQa) { $RunQa = $true }
if ($DiningCameraQa) { $DiningCameraBuild = $true }
if ($NeighborhoodQa -or $EditorEffectsQa -or $SurfaceFinishesQa -or $DiningCameraQa) { $RunQa = $true }
$taskRepo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$taskProject = Join-Path $taskRepo 'Integration/ApprovedEditorV2/UnityProject'
$taskEffectsBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_Efectos_20261201'
$taskBuild = $taskEffectsBuild
$taskEvidence = Join-Path $taskRepo 'output/EditorV2Efectos'
if ($SurfaceFinishesBuild) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_Iluminacion_20261208'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2Iluminacion'
}
if ($DiningCameraBuild) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_CamaraLateral_20261209'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2CamaraLateral'
}
if ($IvoryBuild) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_Ivory_20261209'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2Ivory'
}
if ($CatalogQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_Catalogo_20261209'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2Catalogo'
}
if ($IvoryFooterQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_BarraMarfil_20261210'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2BarraMarfil'
}
if ($CatalogTicketsQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_FichasCatalogo_20261210'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2FichasCatalogo'
}
if ($CatalogScrollQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_ScrollCatalogo_20261210'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2ScrollCatalogo'
}
if ($NormalHudQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EstacionesGestion_20261211'
    $taskEvidence = Join-Path $taskRepo 'output/EstacionesGestion'
}
if ($EditorPolishQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EstacionesGestion_20261211'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2Ajustes'
}
if ($ManagementPolishQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EstacionesGestion_20261211'
    $taskEvidence = Join-Path $taskRepo 'output/AjustesGestion'
}
if ($LocalizationQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EstacionesGestion_20261211'
    $taskEvidence = Join-Path $taskRepo 'output/Localizacion'
}
if ($DiningTables) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_Mesas_20261216'
    $taskEvidence = Join-Path $taskRepo 'output/Tables16'
}
if ($DiningCollection) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_Catalogo_20261215'
    $taskEvidence = Join-Path $taskRepo 'output/Dining15'
}
if ($StressBattery) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_QA_Stress'
    $taskEvidence = Join-Path $taskRepo 'output/StressBattery'
}
if ($ReferenceFinishesQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_LadrilloHormigon_20261216'
    $taskEvidence = Join-Path $taskRepo 'output/Acabados16'
}
if ($SageFinishesQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_SalviaTerracota_20261217'
    $taskEvidence = Join-Path $taskRepo 'output/Salvia17'
}
if ($SlateFinishesQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_MarfilPizarraAjuste_20261217'
    $taskEvidence = Join-Path $taskRepo 'output/PizarraCalida17'
}
if ($OakFinishesQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_RobleCal_20261217'
    $taskEvidence = Join-Path $taskRepo 'output/Roble17'
}
if ($KitchenDeliveriesQa) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_CocinaCorregida_20261218'
    $taskEvidence = Join-Path $taskRepo 'output/Cocina18'
}
$taskApprovedRelease = $taskBuild -eq $taskEffectsBuild -and
    !$NeighborhoodQa -and !$EditorEffectsQa -and !$PerimeterJoinsQa
$taskStructuralBuild = $PerimeterJoinsQa
if ($taskStructuralBuild) {
    $taskBuild = Join-Path $taskRepo 'Builds/BistroBuilder_EditorV2_UnionesEstructurales_20261216'
    $taskEvidence = Join-Path $taskRepo 'output/EditorV2UnionesEstructurales'
}
if ($taskApprovedRelease) {
    $taskVersion = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'ApprovedVersion.txt') -Raw).Trim()
    if ($taskVersion -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version in ApprovedVersion.txt.' }
    $taskBuildRoot = [IO.Path]::GetFullPath((Join-Path $taskRepo 'Builds'))
    $taskReleaseDirectory = Join-Path $taskBuildRoot "BistroBuilder_EditorV2_$taskVersion"
    $taskStagingName = '.pending-editor-v2-' + [Guid]::NewGuid().ToString('N')
    $taskBuild = Join-Path $taskBuildRoot $taskStagingName
    $taskEvidence = Join-Path $taskRepo "output/EditorV2Aprobada/$taskVersion"
}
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
if ($VerifyOnly) {
    if ($taskApprovedRelease) { Write-Output "APPROVED_RELEASE=$taskVersion | $taskReleaseDirectory" }
    Write-Output 'APPROVED_PROJECT_PREFLIGHT=PASS'
    return
}
New-Item -ItemType Directory -Path $taskEvidence -Force | Out-Null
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
if ($taskApprovedRelease) {
    $taskArgs += @('--bb-approved-release-version', $taskVersion, '--bb-approved-release-directory', $taskStagingName)
}
if ($taskStructuralBuild) { $taskArgs += '--bb-perimeter-joins-build' }
if ($SurfaceFinishesBuild) { $taskArgs += '--bb-surface-finishes-build' }
if ($ReferenceFinishesQa) { $taskArgs += '--bb-reference-finishes-build' }
if ($SageFinishesQa) { $taskArgs += '--bb-sage-finishes-build' }
if ($SlateFinishesQa) { $taskArgs += '--bb-slate-finishes-build' }
if ($OakFinishesQa) { $taskArgs += '--bb-oak-lime-finishes-build' }
if ($KitchenDeliveriesQa) { $taskArgs += '--bb-kitchen-deliveries-build' }
if ($DiningCameraBuild) { $taskArgs += '--bb-dining-camera-build' }
if ($IvoryBuild) { $taskArgs += '--bb-ivory-build' }
if ($IvoryFooterQa) { $taskArgs += '--bb-ivory-footer-build' }
if ($CatalogTicketsQa) { $taskArgs += '--bb-catalog-tickets-build' }
if ($CatalogScrollQa) { $taskArgs += '--bb-catalog-scroll-build' }
if ($CatalogQa) { $taskArgs += '--bb-catalog-photo-build' }
if ($NormalHudQa -or $EditorPolishQa -or $ManagementPolishQa -or $LocalizationQa) { $taskArgs += '--bb-normal-hud-build' }
if ($LocalizationQa) { $taskArgs += '--bb-localization-build' }
if ($DiningTables) { $taskArgs += '--bb-normal-hud-build', '--bb-dining-tables-build' }
if ($DiningCollection) { $taskArgs += '--bb-normal-hud-build', '--bb-dining-collection-build' }
if ($StressBattery) { $taskArgs += '--bb-normal-hud-build', '--bb-stress-battery-build' }
if ($EditorPolishQa -or $ManagementPolishQa) { $taskArgs += '--bb-editor-polish-build' }
if ($ManagementPolishQa) { $taskArgs += '--bb-management-polish-build' }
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
if ($taskApprovedRelease -and $taskReport.version -ne $taskVersion) {
    throw 'The built player version does not match ApprovedVersion.txt.'
}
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
if ($LocalizationQa) {
    $taskLocaleFailures = @()
    $taskLocaleCodes = @('en','fr','de')
    for ($taskLocale = 1; $taskLocale -le $taskLocaleCodes.Count; $taskLocale++) {
        $taskCode = $taskLocaleCodes[$taskLocale - 1]
        $taskLocaleEvidence = Join-Path $taskEvidence $taskCode
        New-Item -ItemType Directory -Force -Path $taskLocaleEvidence | Out-Null
        $taskLocaleStart = [DateTime]::UtcNow
        $taskQaArgs = @('--bb-approved-startup-qa', '--bb-normal-hud-qa', '--bb-localization-qa',
            '--bb-language', "$taskLocale", '--bb-qa-output', ('"'+$taskLocaleEvidence+'"'),
            '-screen-fullscreen','0','-screen-width','1280','-screen-height','720',
            '-logFile', ('"'+(Join-Path $taskLocaleEvidence 'player.log')+'"'))
        $taskPlayer = Start-Process -FilePath (Join-Path $taskBuild 'BistroBuilder.exe') -ArgumentList $taskQaArgs -WorkingDirectory $taskBuild -WindowStyle Hidden -PassThru
        [void]$taskPlayer.Handle
        $taskPlayer.WaitForExit()
        $taskLocaleReport = Join-Path $taskLocaleEvidence 'startup-report.json'
        if ($taskPlayer.ExitCode -ne 0 -or !(Test-Path -LiteralPath $taskLocaleReport) -or
            (Get-Item -LiteralPath $taskLocaleReport).LastWriteTimeUtc -lt $taskLocaleStart -or
            !(Get-Content -LiteralPath $taskLocaleReport -Raw | ConvertFrom-Json).success) {
            $taskLocaleFailures += $taskCode
        } else { Write-Output "LOCALIZATION_QA_$taskCode=PASS" }
    }
    if ($taskLocaleFailures.Count) { throw ('Localization QA failed: ' + ($taskLocaleFailures -join ', ')) }
    return
}
function Invoke-VerifiedPreview([string]$Evidence, [string[]]$Scenario) {
    New-Item -ItemType Directory -Path $Evidence -Force | Out-Null
    $started = [DateTime]::UtcNow
    $arguments = @('--bb-approved-startup-qa', '--bb-hud-qa', '--bb-personal-qa', '--bb-carta-qa',
        '--bb-qa-output', ('"' + $Evidence + '"'), '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
        '-logFile', ('"' + (Join-Path $Evidence 'player-approved-preview.log') + '"')) + $Scenario
    $player = Start-Process -FilePath (Join-Path $taskBuild 'BistroBuilder.exe') -ArgumentList $arguments -WorkingDirectory $taskBuild -WindowStyle Hidden -PassThru
    [void]$player.Handle
    $player.WaitForExit()
    $reportPath = Join-Path $Evidence 'startup-report.json'
    if ($player.ExitCode -ne 0 -or !(Test-Path -LiteralPath $reportPath) -or
        (Get-Item -LiteralPath $reportPath).LastWriteTimeUtc -lt $started -or
        !(Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json).success) {
        throw "Startup QA failed. See $Evidence"
    }
}

function Assert-ApprovedBuildDirectory([string]$Path) {
    $absolute = [IO.Path]::GetFullPath($Path)
    $buildRoot = Get-Item -LiteralPath $taskBuildRoot
    if (($buildRoot.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        [IO.Path]::GetDirectoryName($absolute) -ne $buildRoot.FullName) {
        throw "Build path escapes the intended Builds directory: $absolute"
    }
    if ((Test-Path -LiteralPath $absolute) -and
        ((Get-Item -LiteralPath $absolute).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Refusing to move a linked build directory: $absolute"
    }
}

if ($taskApprovedRelease) {
    Invoke-VerifiedPreview (Join-Path $taskEvidence 'Cocina') @('--bb-kitchen-deliveries-qa')
    Write-Output 'IVORY_AND_KITCHEN_QA=PASS'
    Invoke-VerifiedPreview (Join-Path $taskEvidence 'Uniones') @('--bb-perimeter-joins-qa')
    Write-Output 'IVORY_AND_PERIMETER_QA=PASS'

    if (!(Test-Path -LiteralPath (Join-Path $taskBuild 'BistroBuilder_Data/data.unity3d') -PathType Leaf)) {
        throw 'The validated build is missing its player data.'
    }
    Assert-ApprovedBuildDirectory $taskBuild
    Assert-ApprovedBuildDirectory $taskReleaseDirectory
    [IO.File]::WriteAllText((Join-Path $taskBuild 'approved-release.txt'), $taskVersion + [Environment]::NewLine,
        [Text.UTF8Encoding]::new($false))

    $previous = $null
    if (Test-Path -LiteralPath $taskReleaseDirectory) {
        $previous = Join-Path $taskBuildRoot ('.previous-editor-v2-' + [Guid]::NewGuid().ToString('N'))
        Assert-ApprovedBuildDirectory $previous
        Move-Item -LiteralPath $taskReleaseDirectory -Destination $previous
    }
    try {
        Move-Item -LiteralPath $taskBuild -Destination $taskReleaseDirectory
    } catch {
        if ($previous -and !(Test-Path -LiteralPath $taskReleaseDirectory)) {
            Move-Item -LiteralPath $previous -Destination $taskReleaseDirectory
        }
        throw
    }
    Write-Output "APPROVED_RELEASE_PUBLISHED=$taskVersion | $taskReleaseDirectory"
    return
}

if ($RunQa) {
    $taskQaArgs = @()
    if ($PerimeterJoinsQa) { $taskQaArgs += '--bb-perimeter-joins-qa' }
    if ($NeighborhoodQa) { $taskQaArgs += @('--bb-neighborhood-qa', '-popupwindow') }
    if ($EditorEffectsQa) { $taskQaArgs += '--bb-editor-effects-qa' }
    if ($SurfaceFinishesQa) { $taskQaArgs += '--bb-surface-finishes-qa' }
    if ($ReferenceFinishesQa) { $taskQaArgs += '--bb-reference-finishes-qa' }
    if ($SageFinishesQa) { $taskQaArgs += '--bb-sage-finishes-qa' }
    if ($SlateFinishesQa) { $taskQaArgs += '--bb-slate-finishes-qa' }
    if ($OakFinishesQa) { $taskQaArgs += '--bb-oak-finishes-qa' }
    if ($KitchenDeliveriesQa) { $taskQaArgs += '--bb-kitchen-deliveries-qa' }
    if ($DiningCameraQa) { $taskQaArgs += '--bb-dining-camera-qa' }
    if ($IvoryQa) { $taskQaArgs += @('--bb-ivory-qa', '--bb-dining-camera-qa') }
    if ($IvoryFooterQa) { $taskQaArgs += @('--bb-ivory-qa', '--bb-ivory-footer-qa') }
    if ($CatalogTicketsQa) { $taskQaArgs += @('--bb-ivory-qa', '--bb-catalog-tickets-qa') }
    if ($CatalogScrollQa) { $taskQaArgs += @('--bb-ivory-qa', '--bb-catalog-scroll-qa') }
    if ($CatalogQa) { $taskQaArgs += @('--bb-catalog-photo-qa') }
    if ($NormalHudQa -or $EditorPolishQa -or $ManagementPolishQa) { $taskQaArgs += '--bb-normal-hud-qa' }
    if ($EditorPolishQa) { $taskQaArgs += '--bb-editor-polish-qa' }
    if ($ManagementPolishQa) { $taskQaArgs += '--bb-management-polish-qa' }
    Invoke-VerifiedPreview $taskEvidence $taskQaArgs
    Write-Output 'IVORY_AND_EDITOR_STARTUP_QA=PASS'
}
