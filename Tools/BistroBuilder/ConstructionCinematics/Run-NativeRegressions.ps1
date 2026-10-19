param([string]$RepoRoot=(Join-Path $PSScriptRoot '..\..\..'),[switch]$SkipResolution)
$ErrorActionPreference='Stop'
$taskRepo=[IO.Path]::GetFullPath($RepoRoot)
$taskBuild=Join-Path $taskRepo 'Builds\Windows\EditorV2_ConstructionEffectsQuality_20261019'
$taskCommon='-bb-editor-v2-fullscreen -bb-workshop-d-preview -bb-workshop-a-preview -bb-construction-effects '
$taskCases=@(
 @{name='functional-final';flag='-bb-construction-effects-qa';screen='-screen-fullscreen 1 -window-mode borderless';report='ConstructionEffectsQA\result.txt'},
 @{name='workshop-final';flag='-bb-workshop-d-qa';screen='-screen-fullscreen 0 -popupwindow -screen-width 1920 -screen-height 1080';report='WorkshopDQA\functional.txt'},
 @{name='resolution-1440';flag='-bb-effects-reference-qa -bb-effects-ultra';screen='-screen-fullscreen 0 -popupwindow -screen-width 2560 -screen-height 1440';report='ReferenceQA\result.txt'}
)
foreach($taskCase in $taskCases){
 if($SkipResolution -and $taskCase.name -eq 'resolution-1440'){continue}
 $taskStarted=[DateTime]::UtcNow
 $taskArgs=$taskCommon+$taskCase.flag+' '+$taskCase.screen+' -logFile "Logs/ConstructionEffectsQuality20261019/'+$taskCase.name+'.log"'
 if($taskCase.name -eq 'resolution-1440'){$taskArgs=$taskArgs.Replace('-bb-editor-v2-fullscreen ','-bb-editor-v2-windowed ')}
 # This QA owns its panel state. The optional A review startup otherwise rebuilds it at frame 150 during its raster comparison.
 if($taskCase.name -eq 'workshop-final'){$taskArgs=$taskArgs.Replace('-bb-workshop-a-preview ','')}
 $taskProcess=Start-Process -FilePath (Join-Path $taskBuild 'BistroBuilder_EditorV2.exe') -ArgumentList $taskArgs -WorkingDirectory $taskRepo -WindowStyle Normal -PassThru
 Write-Output ('REGRESSION='+$taskCase.name+'|PID='+$taskProcess.Id)
 if(-not $taskProcess.WaitForExit(420000)){$taskProcess.CloseMainWindow()|Out-Null;throw ('Regression timed out: '+$taskCase.name)}
 $taskReport=Join-Path $taskBuild $taskCase.report
 if(-not(Test-Path -LiteralPath $taskReport) -or (Get-Item -LiteralPath $taskReport).LastWriteTimeUtc -lt $taskStarted.AddSeconds(-5)){throw 'Missing or stale regression evidence'}
 if($taskProcess.ExitCode -ne 0 -or -not([IO.File]::ReadAllText($taskReport)).StartsWith('PASS')){throw ('Regression failed: '+$taskCase.name+' exit='+$taskProcess.ExitCode+' report='+$taskReport)}
 if($taskCase.name -eq 'resolution-1440' -and -not([IO.File]::ReadAllText((Join-Path $taskBuild 'ReferenceQA\conditions.txt'))).Contains('RESOLUTION=2560x1440')){throw '1440p was not rendered: no resolution PASS claimed. On a limited display use -SkipResolution for the other tests.'}
 Write-Output ('REGRESSION_PASS='+$taskCase.name)
}
foreach($taskCode in @('A','T')){
 $taskArgs=$taskCommon+'-bb-effects-cinematic-qa -bb-effects-perf-only -bb-effects-case='+$taskCode+' -screen-fullscreen 1 -window-mode borderless -logFile "Logs/ConstructionEffectsQuality20261019/performance-fullscreen-'+$taskCode+'.log"'
 $taskStarted=[DateTime]::UtcNow
 $taskProcess=Start-Process -FilePath (Join-Path $taskBuild 'BistroBuilder_EditorV2.exe') -ArgumentList $taskArgs -WorkingDirectory $taskRepo -WindowStyle Normal -PassThru
 Write-Output ('FULLSCREEN_PERFORMANCE='+$taskCode+'|PID='+$taskProcess.Id)
 if(-not $taskProcess.WaitForExit(420000)){$taskProcess.CloseMainWindow()|Out-Null;throw 'Fullscreen performance run timed out'}
 $taskLatest=Join-Path $taskBuild ('CinematicPerformance\LATEST_'+$taskCode+'.txt')
 if((Get-Item -LiteralPath $taskLatest).LastWriteTimeUtc -lt $taskStarted.AddSeconds(-5)){throw 'Stale performance evidence'}
 $taskFolder=([IO.File]::ReadAllText($taskLatest)).Trim()
 if($taskProcess.ExitCode -ne 0 -or -not([IO.File]::ReadAllText((Join-Path $taskFolder 'result.txt'))).StartsWith('PASS')){throw ('Fullscreen performance run failed: '+$taskCode)}
 Write-Output ('FULLSCREEN_PERFORMANCE_PASS='+$taskCode+'|'+$taskFolder)
}
