[CmdletBinding()]
param(
    [string]$ProjectRoot = (Join-Path $PSScriptRoot '..\..'),
    [string]$DotNetPath = '',
    [string]$CompilerPath = '',
    [string]$OutputDirectory = ''
)

# Independent C# gate. Does not start Unity, evaluate MSBuild targets, restore
# packages, regenerate project files, or write to Library/ScriptAssemblies.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProjectRoot = [IO.Path]::GetFullPath($ProjectRoot)
$outputRoot = if ([string]::IsNullOrWhiteSpace($OutputDirectory)) { Join-Path $ProjectRoot 'Temp\VisualIdentityValidation\Compile' } else { [IO.Path]::GetFullPath($OutputDirectory) }
$utf8 = New-Object System.Text.UTF8Encoding($false)
$summary = [ordered]@{
    schemaVersion = 1
    utc = [DateTime]::UtcNow.ToString('o')
    projectRoot = $ProjectRoot
    scope = 'Independent C# compilation; not Unity Play Mode, Player, or visual validation'
    compiler = ''
    runtime = $null
    editor = $null
    environmentError = $null
    exitCode = 3
}

function Get-XmlItems([xml]$Document, [string]$Name) {
    return @($Document.SelectNodes(
        "/*[local-name()='Project']/*[local-name()='ItemGroup']/*[local-name()='$Name']"))
}

function Get-XmlProperty([xml]$Document, [string]$Name, [string]$Default = '') {
    $nodes = @($Document.SelectNodes(
        "/*[local-name()='Project']/*[local-name()='PropertyGroup']/*[local-name()='$Name']"))
    if ($nodes.Count -eq 0) { return $Default }
    return $nodes[$nodes.Count - 1].InnerText
}

function Resolve-ProjectPath([string]$BasePath, [string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value) -or $Value.Contains('$(')) {
        throw "Unresolved project path: '$Value'. Generate Unity project files before using this gate."
    }
    if ([IO.Path]::IsPathRooted($Value)) { return [IO.Path]::GetFullPath($Value) }
    return [IO.Path]::GetFullPath((Join-Path $BasePath $Value))
}

function Quote-Rsp([string]$Value) {
    if ($Value.Contains('"') -or $Value.Contains("`r") -or $Value.Contains("`n")) {
        throw 'A compiler argument contains an unsupported quote or newline.'
    }
    return '"' + $Value + '"'
}

function Write-Utf8([string]$Path, [string]$Value) {
    [IO.File]::WriteAllText($Path, $Value, $utf8)
}

function Add-ExistingSources(
    [System.Collections.Generic.HashSet[string]]$Sources,
    [string]$Directory,
    [bool]$ExcludeEditorDirectories
) {
    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) { return }
    # Files owned by an asmdef are compiled by their own Unity assembly, not
    # Assembly-CSharp. This also prevents future nested modules being absorbed.
    $assemblyRoots = @(Get-ChildItem -LiteralPath $Directory -Recurse -File -Filter '*.asmdef' |
        ForEach-Object { $_.Directory.FullName.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar })
    foreach ($file in Get-ChildItem -LiteralPath $Directory -Recurse -File -Filter '*.cs') {
        $relative = $file.FullName.Substring($Directory.Length).TrimStart('\', '/')
        if ($ExcludeEditorDirectories -and $relative -match '(^|[\\/])Editor([\\/]|$)') { continue }
        $ownedElsewhere = $false
        foreach ($assemblyRoot in $assemblyRoots) {
            if ($file.FullName.StartsWith($assemblyRoot, [StringComparison]::OrdinalIgnoreCase)) {
                $ownedElsewhere = $true
                break
            }
        }
        if (-not $ownedElsewhere) { [void]$Sources.Add($file.FullName) }
    }
}

function Invoke-AssemblyCompilation(
    [string]$Stage,
    [string]$ProjectFile,
    [string]$AdditionalSourceDirectory,
    [bool]$ExcludeEditorDirectories,
    [string]$RuntimeAssembly = ''
) {
    $projectFilePath = Join-Path $ProjectRoot $ProjectFile
    if (-not (Test-Path -LiteralPath $projectFilePath -PathType Leaf)) {
        throw "Missing generated project: $projectFilePath. Open/generate it with Unity separately."
    }
    [xml]$document = [IO.File]::ReadAllText($projectFilePath)
    $assemblyName = Get-XmlProperty $document 'AssemblyName' ([IO.Path]::GetFileNameWithoutExtension($ProjectFile))
    $sources = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $references = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $staleSources = New-Object 'System.Collections.Generic.List[string]'
    $missingReferences = New-Object 'System.Collections.Generic.List[string]'

    foreach ($item in Get-XmlItems $document 'Compile') {
        $path = Resolve-ProjectPath $ProjectRoot $item.GetAttribute('Include')
        if (Test-Path -LiteralPath $path -PathType Leaf) { [void]$sources.Add($path) }
        else { $staleSources.Add($path) }
    }
    Add-ExistingSources $sources (Join-Path $ProjectRoot $AdditionalSourceDirectory) $ExcludeEditorDirectories
    if ($Stage -eq 'runtime') { Add-ExistingSources $sources (Join-Path $ProjectRoot 'Assets/ApprovedPreviewQa') $true }
    foreach ($item in Get-XmlItems $document 'Reference') {
        $hint = $item.SelectSingleNode("*[local-name()='HintPath']")
        if ($null -eq $hint) { throw "Reference without HintPath: $($item.GetAttribute('Include'))" }
        $path = Resolve-ProjectPath $ProjectRoot $hint.InnerText
        if (Test-Path -LiteralPath $path -PathType Leaf) { [void]$references.Add($path) }
        else { $missingReferences.Add($path) }
    }
    foreach ($item in Get-XmlItems $document 'ProjectReference') {
        $projectPath = Resolve-ProjectPath $ProjectRoot $item.GetAttribute('Include')
        $dependencyName = [IO.Path]::GetFileNameWithoutExtension($projectPath)
        if (Test-Path -LiteralPath $projectPath -PathType Leaf) {
            [xml]$dependency = [IO.File]::ReadAllText($projectPath)
            $dependencyName = Get-XmlProperty $dependency 'AssemblyName' $dependencyName
        }
        $path = if ($dependencyName -eq 'Assembly-CSharp' -and $RuntimeAssembly) {
            $RuntimeAssembly
        }
        else { Join-Path $ProjectRoot ("Library\ScriptAssemblies\" + $dependencyName + '.dll') }
        if (Test-Path -LiteralPath $path -PathType Leaf) { [void]$references.Add($path) }
        else { $missingReferences.Add($path) }
    }
    if ($sources.Count -eq 0) { throw "$Stage has no source files." }
    if ($missingReferences.Count -gt 0) {
        Write-Utf8 (Join-Path $outputRoot "$Stage.missing-references.txt") ($missingReferences -join "`r`n")
        throw "$Stage has $($missingReferences.Count) missing local references; see $Stage.missing-references.txt. Import the project with Unity separately; this script never restores packages."
    }

    $assemblyPath = Join-Path $outputRoot ($assemblyName + '.dll')
    $rspPath = Join-Path $outputRoot "$Stage.rsp"
    $logPath = Join-Path $outputRoot "$Stage.log"
    $arguments = New-Object 'System.Collections.Generic.List[string]'
    foreach ($argument in @('/target:library', '/nostdlib+', '/nologo', '/utf8output', '/deterministic+', '/debug:portable', '/optimize-', '/warn:4', '/fullpaths')) {
        $arguments.Add($argument)
    }
    $arguments.Add('/langversion:' + (Get-XmlProperty $document 'LangVersion' '9.0'))
    $arguments.Add('/unsafe' + $(if ((Get-XmlProperty $document 'AllowUnsafeBlocks' 'False') -eq 'True') { '+' } else { '-' }))
    $constants = Get-XmlProperty $document 'DefineConstants'
    if ($constants) { $arguments.Add('/define:' + $constants) }
    $noWarn = Get-XmlProperty $document 'NoWarn'
    if ($noWarn) { $arguments.Add('/nowarn:' + $noWarn) }
    $arguments.Add('/out:' + (Quote-Rsp $assemblyPath))
    foreach ($path in @($references | Sort-Object)) { $arguments.Add('/reference:' + (Quote-Rsp $path)) }
    # Use locally available analyzers/source generators from the generated
    # project. Missing optional VS analyzers do not invalidate C# compilation.
    $omittedAnalyzers = New-Object 'System.Collections.Generic.List[string]'
    foreach ($item in Get-XmlItems $document 'Analyzer') {
        $path = Resolve-ProjectPath $ProjectRoot $item.GetAttribute('Include')
        if (Test-Path -LiteralPath $path -PathType Leaf) { $arguments.Add('/analyzer:' + (Quote-Rsp $path)) }
        else { $omittedAnalyzers.Add($path) }
    }
    foreach ($path in @($sources | Sort-Object)) { $arguments.Add((Quote-Rsp $path)) }
    Write-Utf8 $rspPath (($arguments -join "`r`n") + "`r`n")
    Write-Utf8 (Join-Path $outputRoot "$Stage.sources.txt") ((@($sources | Sort-Object) -join "`r`n") + "`r`n")
    Write-Utf8 (Join-Path $outputRoot "$Stage.references.txt") ((@($references | Sort-Object) -join "`r`n") + "`r`n")

    # ProcessStartInfo uses no shell. Both streams are consumed concurrently.
    $startInfo = New-Object System.Diagnostics.ProcessStartInfo
    $startInfo.FileName = $DotNetPath
    $startInfo.Arguments = (Quote-Rsp $CompilerPath) + ' /noconfig ' + (Quote-Rsp ('@' + $rspPath))
    $startInfo.WorkingDirectory = $ProjectRoot
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $startInfo
    $watch = [Diagnostics.Stopwatch]::StartNew()
    try {
        [void]$process.Start()
        $stdoutTask = $process.StandardOutput.ReadToEndAsync()
        $stderrTask = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        $log = $stdoutTask.GetAwaiter().GetResult() + $stderrTask.GetAwaiter().GetResult()
        $compilerExitCode = $process.ExitCode
    }
    finally {
        $watch.Stop()
        $process.Dispose()
    }
    Write-Utf8 $logPath $log
    $errorLines = @($log -split '\r?\n' | Where-Object { $_ -match '\berror [A-Z]+\d+:' })
    $warningLines = @($log -split '\r?\n' | Where-Object { $_ -match '\bwarning [A-Z]+\d+:' })
    $result = [ordered]@{
        status = $(if ($compilerExitCode -eq 0) { 'passed' } else { 'failed' })
        exitCode = $compilerExitCode
        assembly = $assemblyPath
        sourceCount = $sources.Count
        referenceCount = $references.Count
        errorCount = $errorLines.Count
        warningCount = $warningLines.Count
        elapsedSeconds = [Math]::Round($watch.Elapsed.TotalSeconds, 2)
        responseFile = $rspPath
        log = $logPath
        staleGeneratedSources = @($staleSources.ToArray())
        omittedOptionalAnalyzers = @($omittedAnalyzers.ToArray())
    }
    Write-Host ("{0}: {1}; sources={2}; errors={3}; warnings={4}; compilerExit={5}" -f $Stage, $result.status, $sources.Count, $errorLines.Count, $warningLines.Count, $compilerExitCode)
    if ($compilerExitCode -ne 0) {
        if ($errorLines.Count -gt 0) { $errorLines | Select-Object -First 15 | ForEach-Object { Write-Host $_ } }
        else { Write-Host $log }
    }
    return $result
}

try {
    [void][IO.Directory]::CreateDirectory($outputRoot)
    if (-not $DotNetPath) { $DotNetPath = (Get-Command dotnet -CommandType Application -ErrorAction Stop).Source }
    $DotNetPath = [IO.Path]::GetFullPath($DotNetPath)
    if (-not $CompilerPath) {
        # Discovery only; dotnet --list-sdks performs no restore/network access.
        $sdkLines = @(& $DotNetPath --list-sdks)
        $candidates = @(foreach ($line in $sdkLines) {
            if ($line -match '^(\S+)\s+\[(.+)\]$') {
                $version = $Matches[1]
                $path = Join-Path $Matches[2] "$version\Roslyn\bincore\csc.dll"
                if (Test-Path -LiteralPath $path -PathType Leaf) {
                    [pscustomobject]@{ Version = [version]($version -replace '-.*$', ''); Path = $path }
                }
            }
        })
        $chosen = $candidates | Sort-Object Version -Descending | Select-Object -First 1
        if ($null -eq $chosen) { throw 'No local .NET SDK Roslyn compiler found.' }
        $CompilerPath = $chosen.Path
    }
    $CompilerPath = [IO.Path]::GetFullPath($CompilerPath)
    if (-not (Test-Path -LiteralPath $CompilerPath -PathType Leaf)) { throw "Missing compiler: $CompilerPath" }
    $summary.compiler = $CompilerPath
    $summary.runtime = Invoke-AssemblyCompilation 'runtime' 'Assembly-CSharp.csproj' 'Assets\Scripts' $true
    if ($summary.runtime.exitCode -ne 0) {
        $summary.editor = [ordered]@{ status = 'skipped'; reason = 'Runtime compilation failed; no stale runtime assembly is used.' }
        $summary.exitCode = 1
    }
    else {
        $summary.editor = Invoke-AssemblyCompilation 'editor' 'Assembly-CSharp-Editor.csproj' 'Assets\Editor\BistroBuilder\UI' $false $summary.runtime.assembly
        $summary.exitCode = $(if ($summary.editor.exitCode -eq 0) { 0 } else { 2 })
    }
}
catch {
    $summary.environmentError = $_.Exception.Message
    $summary.exitCode = 3
    Write-Host ('Environment/preflight failed: ' + $_.Exception.Message)
}
finally {
    if (Test-Path -LiteralPath $outputRoot -PathType Container) {
        Write-Utf8 (Join-Path $outputRoot 'summary.json') ($summary | ConvertTo-Json -Depth 8)
    }
}
Write-Host ('Report: ' + (Join-Path $outputRoot 'summary.json'))
exit $summary.exitCode
