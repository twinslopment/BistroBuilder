[CmdletBinding()]
param([string[]]$Only, [string]$RunName)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$build = Join-Path $repo 'Builds/BistroBuilder_QA_Stress'
$root = Join-Path $repo 'output/StressBattery'
if ($RunName) { $root = Join-Path $repo "output/$RunName" }
$player = Join-Path $build 'BistroBuilder.exe'
$buildReport = Get-Content -LiteralPath (Join-Path $build 'build-report.json') -Raw | ConvertFrom-Json
if (!$buildReport.success -or $buildReport.version -notmatch 'qa-stress' -or !(Test-Path -LiteralPath $player)) {
    throw 'Build primero con BuildApprovedPreview.ps1 -StressBattery.'
}

$cases = [ordered]@{
    'ivory-camara' = @('--bb-ivory-qa', '--bb-dining-camera-qa')
    'editor-herramientas' = @('--bb-normal-hud-qa', '--bb-battery-case', 'editor-herramientas')
    'editor-inspector' = @('--bb-normal-hud-qa', '--bb-editor-polish-qa')
    'editor-efectos' = @('--bb-editor-effects-qa')
    'editor-acabados' = @('--bb-surface-finishes-qa')
    'editor-banos' = @('--bb-bathroom-qa')
    'editor-catalogo' = @('--bb-catalog-scroll-qa')
    'editor-barra' = @('--bb-ivory-footer-qa')
    'barrio-clima' = @('--bb-neighborhood-qa', '-popupwindow')
    'hud' = @('--bb-normal-hud-qa', '--bb-hud-qa')
    'desplegables' = @('--bb-normal-hud-qa', '--bb-management-polish-qa')
}
foreach ($scenario in @('personal','cartas','economia','marketing','reputacion','actividad','opciones',
        'inventario','proveedores','reservas','presion-ui','progresion','sin-caja','plantilla-minima',
        'plantilla-amplia','plantilla-parejas','plantilla-extrema','cocina','tres-dias','cuota-normal','autoguardado-normal','autoguardado-amplia','autoguardado-inicio')) {
    $cases[$scenario] = @('--bb-normal-hud-qa', '--bb-battery-case', $scenario)
}
$cases['idioma-en'] = @('--bb-normal-hud-qa','--bb-localization-qa','--bb-language','1')
$cases['idioma-fr'] = @('--bb-normal-hud-qa','--bb-localization-qa','--bb-language','2')
$cases['idioma-de'] = @('--bb-normal-hud-qa','--bb-localization-qa','--bb-language','3')
if ($Only) {
    foreach ($scenario in $Only) {
        if (!$cases.Contains($scenario)) { throw "Caso desconocido: $scenario" }
    }
}

foreach ($case in $cases.GetEnumerator()) {
    if ($Only -and $case.Key -notin $Only) { continue }
    $folder = Join-Path $root $case.Key
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    $runStart = [DateTime]::UtcNow
    $scenarioArgs = @('--bb-approved-startup-qa','--bb-qa-output', ('"'+$folder+'"'),
        '-screen-fullscreen','0','-screen-width','1280','-screen-height','720',
        '-logFile', ('"'+(Join-Path $folder 'player.log')+'"')) + $case.Value
    $proc = Start-Process -FilePath $player -ArgumentList $scenarioArgs -WorkingDirectory $build -WindowStyle Hidden -PassThru
    [void]$proc.Handle
    $timeout = if ($case.Key -in 'cocina','tres-dias','cuota-normal','autoguardado-normal') { 900000 } elseif ($case.Key -like 'plantilla-*') { 340000 } else { 190000 }
    $exited = $proc.WaitForExit($timeout)
    if (!$exited) { $proc.Kill(); $proc.WaitForExit() }
    $resultPath = Join-Path $folder 'startup-report.json'
    $result = if ((Test-Path -LiteralPath $resultPath) -and (Get-Item -LiteralPath $resultPath).LastWriteTimeUtc -ge $runStart) {
        Get-Content -LiteralPath $resultPath -Raw | ConvertFrom-Json
    } else { $null }
    [pscustomobject]@{
        case = $case.Key
        outcome = if (!$exited) {'time_limit'} elseif (!$result) {'no_report'} elseif ($result.success -and $proc.ExitCode -eq 0) {'pass'} else {'fail'}
        phase = if ($result) {$result.phase} else {''}
        error = if ($result) {$result.error} else {''}
        checks = if ($result) {@($result.checks).Count} else {0}
        frames = if ($result) {@($result.frames).Count} else {0}
        exitCode = $proc.ExitCode
        elapsedSeconds = [Math]::Round(([DateTime]::UtcNow - $runStart).TotalSeconds,1)
        version = $buildReport.version
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $folder 'result.json') -Encoding utf8
}
