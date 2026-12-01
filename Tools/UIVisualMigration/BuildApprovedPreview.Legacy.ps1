[CmdletBinding()]
param([switch]$RunQa,[switch]$ManagementQaOnly,[switch]$EditorReferenceQaOnly,[switch]$PersonalQaOnly,[switch]$InterfaceQaOnly,[switch]$DishPhotoQaOnly,[switch]$UseApprovedSceneSnapshot=$true,[switch]$FiveDishesQa,[switch]$ServicePressureQa,[switch]$StaffScheduleQa,[switch]$ThreeDayCycleQa,[switch]$SecondDishBatchQa,[switch]$CompleteCatalogQa,[switch]$SupplierCoverageQa,[switch]$NeighborhoodQa,[string]$BatchFixtureSlot)
if($NeighborhoodQa){$RunQa=$true}
if($StaffScheduleQa){$ServicePressureQa=$true}
if($FiveDishesQa -or $ServicePressureQa -or $ThreeDayCycleQa -or $SecondDishBatchQa -or $CompleteCatalogQa -or $SupplierCoverageQa){$DishPhotoQaOnly=$true;$RunQa=$true}
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$projectRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$buildName='BistroBuilder_TilosClima_20261130'
$batchFixture=$null
if($SecondDishBatchQa -or $CompleteCatalogQa){
 $fixtureRoot=if($CompleteCatalogQa){'output/Tanda2/Carta2/F'}else{'output/Ciclo/Ciclo/Saves'}
 $fixtureId=if($CompleteCatalogQa){'slot_905'}else{'slot_906'}
 if($BatchFixtureSlot){$batchFixture=(Resolve-Path -LiteralPath $BatchFixtureSlot).Path}
 else{$batchFixture=Get-ChildItem (Join-Path $projectRoot $fixtureRoot) -Directory -Recurse -Filter $fixtureId | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName}
 if(!$batchFixture -or !(Test-Path -LiteralPath (Join-Path $batchFixture 'current.json'))){throw ('This Carta QA needs the previous build fixture: '+$fixtureId)}
}
$approvedRoot=Join-Path $projectRoot 'Integration/ApprovedEditorV2/UnityProject'
if(!(Test-Path -LiteralPath $approvedRoot)){$approvedRoot=Join-Path $projectRoot 'Temp/ApprovedEditorV2Integration/UnityProject'}
$approvedAssets=Join-Path $approvedRoot 'Assets'
$sourceRoot='C:/Users/mruperez/.codex/worktrees/editor-v2-galeria-fiel/BistroBuilder'
$templates=Join-Path $PSScriptRoot 'ApprovedBase'
$utf8=[Text.UTF8Encoding]::new($false)
$sceneForBuild='Assets/Scenes/Prototype_Restaurant.unity'
if($UseApprovedSceneSnapshot){
 $sceneForBuild='Assets/UIReviewSnapshot/Prototype_Restaurant.unity'
 $snapshotSource=Join-Path $sourceRoot 'Assets/Scenes/Prototype_Restaurant.unity'
 if((Get-FileHash -LiteralPath $snapshotSource).Hash -ne '6A30BAE258C21D638D09C972051584B52514A359E55B700DADD7D3D22B556CF4'){throw 'Approved snapshot source changed'}
 $snapshotTarget=Join-Path $approvedRoot $sceneForBuild
 New-Item -ItemType Directory -Path (Split-Path -Parent $snapshotTarget) -Force | Out-Null
 if(!(Test-Path -LiteralPath $snapshotTarget) -or (Get-FileHash -LiteralPath $snapshotTarget).Hash -ne (Get-FileHash -LiteralPath $snapshotSource).Hash){Copy-Item -LiteralPath $snapshotSource -Destination $snapshotTarget -Force}
}
$checks=@{}
foreach($path in @('Assets/Scenes/Prototype_Restaurant.unity',
 'Assets/Scripts/Presentation/Opening/BistroBuilderNewGameOpeningPlayerScreen.cs',
 'Assets/Scripts/Presentation/Opening/BistroBuilderNewGameOpeningPlayerScreen.Ivory.cs',
 'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.cs',
 'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.EditModeChromeV2.cs',
 'Assets/Scripts/Application/Opening/BistroBuilderNewGameOpeningService.cs')){
 $sourceHash=(Get-FileHash -LiteralPath (Join-Path $sourceRoot $path)).Hash
 $copyPath=if($path -eq 'Assets/Scenes/Prototype_Restaurant.unity'){$sceneForBuild}else{$path}
 $copyHash=(Get-FileHash -LiteralPath (Join-Path $approvedRoot $copyPath)).Hash
 if($path -eq 'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.cs'){
  & 'C:/Users/mruperez/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' (Join-Path $PSScriptRoot 'StageCartaV4.py') --verify-shell
  if($LASTEXITCODE -ne 0){throw ('Unreviewed shell change outside approved Carta and Options routes: '+$path)}
 } elseif($path -eq 'Assets/Scripts/Application/Opening/BistroBuilderNewGameOpeningService.cs'){
  # Reviewed opening flow with staff schedule validation at the service gate.
  $reviewedOpeningServiceSha='DF38F277E76612BD6E312523790FD9C93929E55BD176D0B36E57B01E4285F662'
  if($copyHash -ne $reviewedOpeningServiceSha){throw ('Unexpected opening service revision: '+$path)}
 } elseif($path -eq 'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.EditModeChromeV2.cs'){
  $reviewedNeighborhoodChromeSha='67BEFD2FECA50CF96A9E7C5DB372B17B807FB2069AF95AEA26C867291E81DBEB'
  if($copyHash -ne $reviewedNeighborhoodChromeSha){throw ('Unexpected editor lighting integration: '+$path)}
 } elseif($sourceHash -ne $copyHash){throw ('Approved baseline mismatch: '+$path)}
 $checks[$copyPath]=$copyHash
}
$checks['BuildScenePath']=$sceneForBuild
if($UseApprovedSceneSnapshot){$checks['WorkingScenePreservedSha256AtStart']=(Get-FileHash -LiteralPath (Join-Path $approvedRoot 'Assets/Scenes/Prototype_Restaurant.unity')).Hash}
$suite=if($SupplierCoverageQa){'Proveedores'}elseif($CompleteCatalogQa){'Catalogo'}elseif($SecondDishBatchQa){'Carta2'}elseif($ThreeDayCycleQa){'Ciclo'}elseif($StaffScheduleQa){'Horarios'}elseif($ServicePressureQa){'Presion'}elseif($FiveDishesQa){'CincoPlatos'}elseif($DishPhotoQaOnly){'Carta'}elseif($PersonalQaOnly){'Personal'}elseif($EditorReferenceQaOnly){'Edicion'}elseif($InterfaceQaOnly){'Interfaz'}elseif($ManagementQaOnly){'Gestion'}else{'Arranque'}
# SaveGame nests a generation and section names below the evidence folder.
# Keep this path short for Windows players that still enforce MAX_PATH.
$evidence=if($NeighborhoodQa){Join-Path $projectRoot 'output/TilosClima'}else{Join-Path $projectRoot "output/Carta57/$suite"}
New-Item -ItemType Directory -Path $evidence -Force | Out-Null
$checks | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $evidence 'approved-source-files.json') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $templates 'TopNavigationV21.cs.txt') -Destination (Join-Path $approvedAssets 'Scripts/Presentation/UI/BistroBuilderUiShell.TopNavigationV3.cs') -Force
$resourceTarget=Join-Path $approvedAssets 'Resources/BistroBuilder/UI/TopbarV21'
New-Item -ItemType Directory -Path $resourceTarget -Force | Out-Null
Copy-Item -Path (Join-Path $projectRoot 'Assets/Resources/BistroBuilder/UI/TopbarV21/*') -Destination $resourceTarget -Force -Recurse
$typeTarget=Join-Path $approvedAssets 'Resources/BistroBuilder/UI/Typography'
Copy-Item -Path (Join-Path $projectRoot 'Assets/Resources/BistroBuilder/UI/Typography/Fraunces*') -Destination $typeTarget -Force
$typePath=Join-Path $approvedAssets 'Scripts/Presentation/UI/BistroBuilderTypography.cs'
$typeText=Get-Content -LiteralPath (Join-Path $sourceRoot 'Assets/Scripts/Presentation/UI/BistroBuilderTypography.cs') -Raw
$typeText=$typeText.Replace('title = Resources.Load<TMP_FontAsset>("BistroBuilder/UI/Typography/Recoleta-SDF");',
 'var freeTitle = Resources.Load<Font>("BistroBuilder/UI/Typography/Fraunces9ptSoft-SemiBold"); if (freeTitle != null) { title = TMP_FontAsset.CreateFontAsset(freeTitle); title.name = "Fraunces runtime"; return title; } title = Resources.Load<TMP_FontAsset>("BistroBuilder/UI/Typography/Recoleta-SDF");')
[IO.File]::WriteAllText($typePath,$typeText,$utf8)
Copy-Item -LiteralPath (Join-Path $templates 'V30ButtonMotion.cs.txt') -Destination (Join-Path $approvedAssets 'Scripts/Presentation/UI/BistroBuilderV30ButtonMotion.cs') -Force
$installer=Get-Content -LiteralPath (Join-Path $projectRoot 'Assets/Scripts/Presentation/UI/BistroBuilderV30ButtonInstaller.cs') -Raw
$installer=$installer.Replace('IsEditorChrome(button.transform))','IsEditorChrome(button.transform) || button.GetComponent<BistroBuilderOpeningButtonFeedback>() != null)')
[IO.File]::WriteAllText((Join-Path $approvedAssets 'Scripts/Presentation/UI/BistroBuilderV30ButtonInstaller.cs'),$installer,$utf8)
& 'C:/Users/mruperez/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' (Join-Path $PSScriptRoot 'StageCartaV4.py')
if($LASTEXITCODE -ne 0){throw 'V4 Carta staging failed'}
Copy-Item -LiteralPath (Join-Path $templates 'OpcionesCore.cs.txt') -Destination (Join-Path $approvedAssets 'Scripts/Presentation/UI/BistroBuilderOptionsScreen.cs') -Force
& 'C:/Users/mruperez/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' (Join-Path $PSScriptRoot 'StageActividad.py')
if($LASTEXITCODE -ne 0){throw 'Approved Activity staging failed'}
& 'C:/Users/mruperez/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' (Join-Path $PSScriptRoot 'StageManagement.py')
if($LASTEXITCODE -ne 0){throw 'Approved management staging failed'}
Copy-Item -LiteralPath (Join-Path $templates 'ApprovedBuild.cs.txt') -Destination (Join-Path $approvedAssets 'Editor/BistroBuilder/UI/BistroBuilderApprovedPreviewBuild.cs') -Force
$qaSource=Join-Path $approvedAssets 'ApprovedPreviewQa'
New-Item -ItemType Directory -Path $qaSource -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $templates 'StartupProbe.cs.txt') -Destination (Join-Path $qaSource 'BistroBuilderApprovedStartupProbe.cs') -Force
Copy-Item -LiteralPath (Join-Path $templates 'MenuPressure.cs.txt') -Destination (Join-Path $qaSource 'BistroBuilderApprovedStartupProbe.Pressure.cs') -Force
& 'C:/Users/mruperez/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' (Join-Path $PSScriptRoot 'PrepareMissingCatalogGeometry.py')
if($LASTEXITCODE -ne 0){throw 'Small GLB geometry staging failed'}
& 'C:/Users/mruperez/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' (Join-Path $PSScriptRoot 'PreparePublishedVisualBindings.py')
if($LASTEXITCODE -ne 0){throw 'Published visual metadata staging failed'}
$log=Join-Path $evidence 'Logs/build-approved-preview.log'
New-Item -ItemType Directory -Path (Split-Path -Parent $log) -Force | Out-Null
$arguments=@('-batchmode','-projectPath',('"'+$approvedRoot+'"'),'-executeMethod','BistroBuilderApprovedPreviewBuild.Run','-logFile',('"'+$log+'"'))
if($UseApprovedSceneSnapshot){$arguments+='--bb-approved-scene-snapshot'}
$process=Start-Process 'C:/Program Files/Unity/Hub/Editor/6000.3.19f1/Editor/Unity.exe' -ArgumentList $arguments -WorkingDirectory $approvedRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $evidence 'Logs/unity-stdout.log') -RedirectStandardError (Join-Path $evidence 'Logs/unity-stderr.log')
[void]$process.Handle
$process.WaitForExit()
if($process.ExitCode -ne 0){throw ('Approved build failed: '+$process.ExitCode+'; '+$log)}
if($RunQa){
 $exe=Join-Path $projectRoot "Builds/$buildName/BistroBuilder.exe"
 $playerLog=Join-Path $evidence 'Logs/player-approved-preview.log'
 $qaWidth=if($DishPhotoQaOnly){'1600'}else{'1280'}
 $qaHeight=if($DishPhotoQaOnly){'900'}else{'720'}
 $args=@('--bb-approved-startup-qa','--bb-hud-qa','--bb-personal-qa','--bb-carta-qa','--bb-qa-output',('"'+$evidence+'"'),'-screen-fullscreen','0','-screen-width',$qaWidth,'-screen-height',$qaHeight,'-logFile',('"'+$playerLog+'"'))
 if($ManagementQaOnly){$args+='--bb-management-qa-only'}
 if($EditorReferenceQaOnly){$args+='--bb-editor-reference-qa-only'}
 if($PersonalQaOnly){$args+='--bb-personal-qa-only'}
 if($InterfaceQaOnly){$args+='--bb-interface-qa-only'}
 if($DishPhotoQaOnly){$args+=@('--bb-dish-photo-qa-only','-popupwindow')}
 if($NeighborhoodQa){$args+=@('--bb-neighborhood-qa','-popupwindow')}
 if($FiveDishesQa){$args+='--bb-five-dishes-qa'}
 if($ServicePressureQa){$args+='--bb-service-pressure-qa'}
 if($ThreeDayCycleQa){$args+='--bb-three-day-cycle-qa'}
 if($SecondDishBatchQa){$args+=@('--bb-second-dish-batch-slot',('"'+$batchFixture+'"'))}
 if($CompleteCatalogQa){$args+=@('--bb-complete-catalog-slot',('"'+$batchFixture+'"'))}
 if($SupplierCoverageQa){$args+='--bb-supplier-coverage-qa'}
 $started=[DateTime]::UtcNow
 [IO.File]::WriteAllText((Join-Path $evidence 'process-started-utc.txt'),$started.ToString('O'),$utf8)
 $player=Start-Process $exe -ArgumentList $args -WindowStyle Hidden -PassThru
 [void]$player.Handle
 $player.WaitForExit()
 if($player.ExitCode -ne 0){throw ('Approved startup verification failed: '+$player.ExitCode+'; '+$playerLog)}
 $reportPath=Join-Path $evidence 'startup-report.json'
 $report=Get-Item -LiteralPath $reportPath -ErrorAction SilentlyContinue
 if($null -eq $report -or $report.LastWriteTimeUtc -lt $started){
  throw ('Approved startup verification ended without a current report; '+$playerLog)
 }
 if(!(Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json).success){
  throw ('Approved startup verification reported failure; '+$reportPath)
 }
}
