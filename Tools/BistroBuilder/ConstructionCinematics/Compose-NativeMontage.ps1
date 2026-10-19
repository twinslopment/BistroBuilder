param([Parameter(Mandatory=$true)][string]$Videos)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]|Out-Null
[Windows.Storage.StorageFolder,Windows.Storage,ContentType=WindowsRuntime]|Out-Null
[Windows.Media.Editing.MediaClip,Windows.Media.Editing,ContentType=WindowsRuntime]|Out-Null
[Windows.Media.Editing.MediaComposition,Windows.Media.Editing,ContentType=WindowsRuntime]|Out-Null
[Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media.MediaProperties,ContentType=WindowsRuntime]|Out-Null
[Windows.Media.MediaProperties.VideoEncodingQuality,Windows.Media.MediaProperties,ContentType=WindowsRuntime]|Out-Null
[Windows.Media.Transcoding.TranscodeFailureReason,Windows.Media.Transcoding,ContentType=WindowsRuntime]|Out-Null
[Windows.Storage.FileProperties.VideoProperties,Windows.Storage.FileProperties,ContentType=WindowsRuntime]|Out-Null
function Await-Operation($TaskOperation,[Type]$ResultType){
 $taskMethod=[System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object {$_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetGenericArguments().Count -eq 1 -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'}|Select-Object -First 1
 $taskPending=$taskMethod.MakeGenericMethod($ResultType).Invoke($null,@($TaskOperation));$taskPending.GetAwaiter().GetResult()
}
function Await-Progress($TaskOperation,[Type]$ResultType){
 $taskMethod=[System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object {$_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetGenericArguments().Count -eq 2 -and $_.GetParameters().Count -eq 1}|Select-Object -First 1
 $taskPending=$taskMethod.MakeGenericMethod($ResultType,[double]).Invoke($null,@($TaskOperation));$taskPending.GetAwaiter().GetResult()
}
$taskRoot=[IO.Path]::GetFullPath($Videos)
$taskComposition=New-Object Windows.Media.Editing.MediaComposition
foreach($taskCode in @('A','C','E','I','K','T')){foreach($taskKind in @('muro','habitacion')){
 $taskPath=Join-Path $taskRoot ($taskCode+'_'+$taskKind+'_normal.mp4')
 $taskFile=Await-Operation ([Windows.Storage.StorageFile]::GetFileFromPathAsync($taskPath)) ([Windows.Storage.StorageFile])
 $taskClip=Await-Operation ([Windows.Media.Editing.MediaClip]::CreateFromFileAsync($taskFile)) ([Windows.Media.Editing.MediaClip])
 [System.Collections.Generic.ICollection[Windows.Media.Editing.MediaClip]].GetMethod('Add').Invoke($taskComposition.Clips,@($taskClip))
}}
$taskFolder=Await-Operation ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($taskRoot)) ([Windows.Storage.StorageFolder])
$taskOutput=Await-Operation ($taskFolder.CreateFileAsync('SEIS_EFECTOS_DOCE_CASOS.mp4',[Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])
$taskProfile=[Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp4([Windows.Media.MediaProperties.VideoEncodingQuality]::HD1080p)
$taskProfile.Video.FrameRate.Numerator=30;$taskProfile.Video.FrameRate.Denominator=1;$taskProfile.Video.Bitrate=12000000
$taskResult=Await-Progress ($taskComposition.RenderToFileAsync($taskOutput,[Windows.Media.Editing.MediaTrimmingPreference]::Precise,$taskProfile)) ([Windows.Media.Transcoding.TranscodeFailureReason])
if($taskResult -ne [Windows.Media.Transcoding.TranscodeFailureReason]::None){throw ('Montage encoding failed: '+$taskResult)}
$taskProperties=Await-Operation ($taskOutput.Properties.GetVideoPropertiesAsync()) ([Windows.Storage.FileProperties.VideoProperties])
$taskLine='SEIS_EFECTOS_DOCE_CASOS.mp4|'+$taskProperties.Width+'x'+$taskProperties.Height+'|'+$taskProperties.Duration.TotalSeconds+' seconds|12 native Unity sequences'
Add-Content -LiteralPath (Join-Path $taskRoot 'ENCODING_REPORT.txt') -Value $taskLine
Write-Output $taskLine
