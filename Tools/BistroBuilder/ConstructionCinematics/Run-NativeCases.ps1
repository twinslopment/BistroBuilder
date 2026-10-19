param([string[]]$Codes=@('A','C','E','I','K','T'),[switch]$Windowed,[string]$RepoRoot=(Join-Path $PSScriptRoot '..\..\..'))
$ErrorActionPreference='Stop'
$taskRepo=[IO.Path]::GetFullPath($RepoRoot)
$taskBuild=Join-Path $taskRepo 'Builds\Windows\EditorV2_ConstructionEffectsQuality_20261019'
$taskResults=@()
foreach($taskCode in $Codes){
 $taskStarted=[DateTime]::UtcNow
 $taskAssembly=Join-Path $taskBuild 'BistroBuilder_EditorV2_Data/Managed/Assembly-CSharp.dll'
 $taskAssemblyHash=(Get-FileHash -LiteralPath $taskAssembly).Hash
 $taskScreen=if($Windowed){'-screen-fullscreen 0 -popupwindow -screen-width 1920 -screen-height 1080'}else{'-screen-fullscreen 1 -window-mode borderless'}
 $taskArgs='-bb-editor-v2-fullscreen -bb-workshop-d-preview -bb-workshop-a-preview -bb-construction-effects -bb-effects-cinematic-qa -bb-effects-case='+$taskCode+' '+$taskScreen+' -logFile "Logs/ConstructionEffectsQuality20261019/cinematic-final-'+$taskCode+'.log"'
 if($Windowed){$taskArgs=$taskArgs.Replace('-bb-editor-v2-fullscreen ','-bb-editor-v2-windowed ')}
 $taskProcess=Start-Process -FilePath (Join-Path $taskBuild 'BistroBuilder_EditorV2.exe') -ArgumentList $taskArgs -WorkingDirectory $taskRepo -WindowStyle Normal -PassThru
 Write-Output ('NATIVE_CASE='+$taskCode+'|PID='+$taskProcess.Id)
 # Keep the parent job alive until the native player finishes. Never leave an orphaned capture process.
 if(-not $taskProcess.WaitForExit(420000)){$taskProcess.CloseMainWindow()|Out-Null;throw ('Native case timed out: '+$taskCode)}
 $taskLatest=Join-Path $taskBuild ('CinematicReview\LATEST_'+$taskCode+'.txt')
 if(-not(Test-Path -LiteralPath $taskLatest)){throw ('No evidence path for '+$taskCode)}
 if((Get-Item -LiteralPath $taskLatest).LastWriteTimeUtc -lt $taskStarted.AddSeconds(-5)){throw ('Stale evidence for '+$taskCode)}
 $taskRun=([IO.File]::ReadAllText($taskLatest)).Trim();$taskReport=[IO.File]::ReadAllText((Join-Path $taskRun 'result.txt'))
 if($taskProcess.ExitCode -ne 0 -or -not $taskReport.StartsWith('PASS')){throw ('Native case did not complete. No PASS claimed. '+$taskCode+' exit='+$taskProcess.ExitCode+' report='+$taskRun)}
 if((Get-FileHash -LiteralPath $taskAssembly).Hash -ne $taskAssemblyHash){throw 'Player assembly changed during capture'}
 @{assembly_sha256=$taskAssemblyHash;provenance='Supervised native exit zero and fresh PASS';build_report_sha256=(Get-FileHash -LiteralPath (Join-Path $taskBuild 'BUILD_REPORT.txt')).Hash}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $taskRun 'BUILD_STAMP.json') -Encoding utf8
 $taskResults+=@{code=$taskCode;folder=$taskRun;exit=$taskProcess.ExitCode;result='PASS'}
 $taskResults|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $taskBuild 'CINEMATIC_RUNS.json') -Encoding utf8
 Write-Output ('NATIVE_CASE_PASS='+$taskCode+'|'+$taskRun)
}
