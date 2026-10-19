param([Parameter(Mandatory=$true)][string]$FramesRoot,[Parameter(Mandatory=$true)][string]$Output,[switch]$Single)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime] | Out-Null
[Windows.Storage.StorageFolder,Windows.Storage,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.Editing.MediaClip,Windows.Media.Editing,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.Editing.MediaComposition,Windows.Media.Editing,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media.MediaProperties,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.MediaProperties.VideoEncodingQuality,Windows.Media.MediaProperties,ContentType=WindowsRuntime] | Out-Null
[Windows.Media.Transcoding.TranscodeFailureReason,Windows.Media.Transcoding,ContentType=WindowsRuntime] | Out-Null
[Windows.Storage.FileProperties.VideoProperties,Windows.Storage.FileProperties,ContentType=WindowsRuntime] | Out-Null
function Await-Operation($TaskOperation,[Type]$ResultType){
 $taskMethod=[System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {$_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetGenericArguments().Count -eq 1 -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'} | Select-Object -First 1
 $taskPending=$taskMethod.MakeGenericMethod($ResultType).Invoke($null,@($TaskOperation));$taskPending.GetAwaiter().GetResult()
}
function Await-Progress($TaskOperation,[Type]$ResultType){
 $taskMethod=[System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {$_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetGenericArguments().Count -eq 2 -and $_.GetParameters().Count -eq 1} | Select-Object -First 1
 $taskPending=$taskMethod.MakeGenericMethod($ResultType,[double]).Invoke($null,@($TaskOperation));$taskPending.GetAwaiter().GetResult()
}
$taskOutputPath=[IO.Path]::GetFullPath($Output)
[IO.Directory]::CreateDirectory($taskOutputPath) | Out-Null
$taskStorageFolder=Await-Operation ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($taskOutputPath)) ([Windows.Storage.StorageFolder])
$taskCases=if($Single){@(Get-Item -LiteralPath $FramesRoot)}else{@(Get-ChildItem -LiteralPath $FramesRoot -Directory)}
foreach($taskCase in $taskCases){
 $taskImages=@(Get-ChildItem -LiteralPath $taskCase.FullName -File | Where-Object {$_.Extension -eq '.jpg' -or $_.Extension -eq '.png'} | Sort-Object Name)
 if($taskImages.Count -eq 0){continue}
 foreach($taskRate in @(30,15)){
  $taskComposition=New-Object Windows.Media.Editing.MediaComposition
  foreach($taskImage in $taskImages){
   $taskStorageImage=Await-Operation ([Windows.Storage.StorageFile]::GetFileFromPathAsync($taskImage.FullName)) ([Windows.Storage.StorageFile])
   $taskClip=Await-Operation ([Windows.Media.Editing.MediaClip]::CreateFromImageFileAsync($taskStorageImage,[TimeSpan]::FromTicks([math]::Round(10000000.0/$taskRate)))) ([Windows.Media.Editing.MediaClip])
   [System.Collections.Generic.ICollection[Windows.Media.Editing.MediaClip]].GetMethod('Add').Invoke($taskComposition.Clips,@($taskClip))
  }
  $taskSuffix=if($taskRate -eq 30){'normal'}else{'lento'}
  $taskName=$taskCase.Name+'_'+$taskSuffix+'.mp4'
  $taskFile=Await-Operation ($taskStorageFolder.CreateFileAsync($taskName,[Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])
  $taskProfile=[Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp4([Windows.Media.MediaProperties.VideoEncodingQuality]::HD1080p)
  $taskProfile.Video.FrameRate.Numerator=30;$taskProfile.Video.FrameRate.Denominator=1;$taskProfile.Video.Bitrate=12000000
  $taskResult=Await-Progress ($taskComposition.RenderToFileAsync($taskFile,[Windows.Media.Editing.MediaTrimmingPreference]::Precise,$taskProfile)) ([Windows.Media.Transcoding.TranscodeFailureReason])
  if($taskResult -ne [Windows.Media.Transcoding.TranscodeFailureReason]::None){throw ('Video encoding failed: '+$taskName+' '+$taskResult)}
  $taskProperties=Await-Operation ($taskFile.Properties.GetVideoPropertiesAsync()) ([Windows.Storage.FileProperties.VideoProperties])
  if($taskProperties.Width -ne 1920 -or $taskProperties.Height -ne 1080 -or [math]::Abs($taskProperties.Duration.TotalSeconds-$taskImages.Count/[double]$taskRate) -gt .08){throw ('Encoded dimensions or duration mismatch: '+$taskName)}
  $taskLine=$taskName+'|'+$taskProperties.Width+'x'+$taskProperties.Height+'|'+$taskProperties.Duration.TotalSeconds+' seconds|'+$taskImages.Count+' native Unity frames'
  Add-Content -LiteralPath (Join-Path $taskOutputPath 'ENCODING_REPORT.txt') -Value $taskLine
  Write-Output $taskLine
 }
}
