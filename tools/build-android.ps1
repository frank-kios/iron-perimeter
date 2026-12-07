<#
.SYNOPSIS
  One-click Windows helper: import + EditMode tests + Android debug APK, with plain-text logs.

.DESCRIPTION
  Finds the Unity editor pinned in ProjectSettings/ProjectVersion.txt, then runs in batch mode:
    1. project import / compile        (Builds/logs/<time>/1-import.log)
    2. EditMode tests                  (Builds/logs/<time>/2-editmode-tests.log + .xml)
    3. optional PlayMode tests         (-WithPlayMode)
    4. Android debug APK build         (Builds/logs/<time>/3-build-android.log)
  Everything ends up in Builds/logs/<time>/summary.txt (also copied to Builds/logs/latest-summary.txt):
  steps OK/FAILED and the first errors. If something fails, send that one file back.

  Close the Unity editor for this project first (batch mode cannot open a project that is already open).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File tools\build-android.ps1
  powershell -ExecutionPolicy Bypass -File tools\build-android.ps1 -SkipTests
#>
[CmdletBinding()]
param(
    [string]$UnityExe = "",
    [switch]$SkipTests,
    [switch]$WithPlayMode,
    [switch]$NoPause
)

$ErrorActionPreference = "Stop"
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $projectRoot

$apkRelative = "Builds\Android\IronPerimeter-debug.apk"
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$logDir = Join-Path $projectRoot ("Builds\logs\" + $stamp)
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$summaryFile = Join-Path $logDir "summary.txt"
$summary = New-Object System.Collections.Generic.List[string]
$stepResults = New-Object System.Collections.Generic.List[string]
$allOk = $true

function Add-Summary([string]$line) { $summary.Add($line) | Out-Null }

function Get-ProjectVersion {
    $line = Select-String -Path (Join-Path $projectRoot "ProjectSettings\ProjectVersion.txt") -Pattern "^m_EditorVersion:\s*(\S+)" | Select-Object -First 1
    if (-not $line) { throw "Could not read ProjectSettings\ProjectVersion.txt" }
    return $line.Matches[0].Groups[1].Value
}

function Find-UnityEditor([string]$version) {
    $candidates = New-Object System.Collections.Generic.List[string]
    if ($UnityExe) { $candidates.Add($UnityExe) }
    if ($env:UNITY_EDITOR) { $candidates.Add($env:UNITY_EDITOR) }
    $roots = New-Object System.Collections.Generic.List[string]
    $roots.Add("C:\Program Files\Unity\Hub\Editor")
    $secondary = if ($env:APPDATA) { Join-Path $env:APPDATA "UnityHub\secondaryInstallPath.json" } else { "" }
    if ($secondary -and (Test-Path $secondary)) {
        try {
            $path = (Get-Content $secondary -Raw | ConvertFrom-Json)
            if ($path) { $roots.Add([string]$path) }
        } catch { }
    }
    foreach ($drive in @("C", "D", "E")) {
        $roots.Add($drive + ":\Unity\Hub\Editor")
        $roots.Add($drive + ":\Program Files\Unity\Hub\Editor")
    }
    foreach ($root in $roots) { $candidates.Add($root.TrimEnd("\") + "\" + $version + "\Editor\Unity.exe") }
    foreach ($candidate in $candidates) {
        try {
            if ($candidate -and (Test-Path $candidate)) { return (Resolve-Path $candidate).Path }
        } catch { }
    }
    return $null
}

function Get-FirstErrors([string]$logFile, [int]$max = 20) {
    if (-not (Test-Path $logFile)) { return @("(no log file produced: $logFile)") }
    $strong = "(error CS\d+)|(^\s*error\b)|(\berror:)|(Error building Player)|(BuildFailedException)|(Exception:)|(Build Failed)|(Scripts have compiler errors)|(Aborting batchmode)|(No valid Unity Editor license)|(Gradle build failed)|(FAILURE: Build failed)|(Android SDK)|(NDK)|(JDK)"
    $weak = "(Failed to)|(Unable to)|(\bFAILED\b)"
    $seen = @{}
    $strongHits = New-Object System.Collections.Generic.List[string]
    $weakHits = New-Object System.Collections.Generic.List[string]
    foreach ($line in (Get-Content $logFile -ErrorAction SilentlyContinue)) {
        if ($line -match "^\s*(at |UnityEngine\.|UnityEditor\.)") { continue }
        $isStrong = $line -match $strong
        $isWeak = (-not $isStrong) -and ($line -match $weak)
        if (-not ($isStrong -or $isWeak)) { continue }
        $trimmed = $line.Trim()
        if ($trimmed.Length -gt 400) { $trimmed = $trimmed.Substring(0, 400) }
        if ($seen.ContainsKey($trimmed)) { continue }
        $seen[$trimmed] = $true
        if ($isStrong) { $strongHits.Add($trimmed) } else { $weakHits.Add($trimmed) }
        if ($strongHits.Count -ge $max) { break }
    }
    $result = New-Object System.Collections.Generic.List[string]
    $result.AddRange($strongHits)
    $room = $max - $result.Count
    if ($room -gt 0 -and $strongHits.Count -lt 5) {
        $take = [Math]::Min($room, $weakHits.Count)
        if ($take -gt 0) { $result.AddRange($weakHits.GetRange(0, $take)) }
    }
    if ($result.Count -eq 0) { $result.Add("(no obvious error line found; open the full log)") }
    return $result
}

function Get-FailedTests([string]$xmlFile) {
    $failed = New-Object System.Collections.Generic.List[string]
    if (-not (Test-Path $xmlFile)) { return $failed }
    try {
        [xml]$doc = Get-Content $xmlFile -Raw
        foreach ($case in $doc.SelectNodes("//test-case[@result='Failed']")) {
            $message = ""
            if ($case.failure -and $case.failure.message) { $message = ($case.failure.message.InnerText -split "`n")[0] }
            $failed.Add($case.fullname + " -> " + $message)
            if ($failed.Count -ge 20) { break }
        }
    } catch { $failed.Add("(could not parse test results: " + $_.Exception.Message + ")") }
    return $failed
}

function Invoke-UnityStep([string]$name, [string]$logName, [string[]]$arguments, [string]$testXml = "") {
    $logFile = Join-Path $logDir $logName
    Write-Host ""
    Write-Host ("=== " + $name + " ===") -ForegroundColor Cyan
    Write-Host ("log: " + $logFile)
    $argList = @("-batchmode", "-nographics", "-buildTarget", "Android", "-projectPath", ('"' + $projectRoot + '"'), "-logFile", ('"' + $logFile + '"')) + $arguments
    $started = Get-Date
    $process = Start-Process -FilePath $script:unity -ArgumentList $argList -PassThru -Wait -NoNewWindow
    $seconds = [int]((Get-Date) - $started).TotalSeconds
    $ok = ($process.ExitCode -eq 0)
    $status = if ($ok) { "OK" } else { "FAILED (exit code " + $process.ExitCode + ")" }
    $script:stepResults.Add(("{0,-28} {1}  [{2}s]" -f $name, $status, $seconds)) | Out-Null
    Write-Host ($name + ": " + $status) -ForegroundColor $(if ($ok) { "Green" } else { "Red" })
    if (-not $ok) {
        $script:allOk = $false
        Add-Summary ""
        Add-Summary ("--- First errors: " + $name + " (full log: " + $logFile + ") ---")
        foreach ($e in (Get-FirstErrors $logFile)) { Add-Summary ("  " + $e) }
        if ($testXml) {
            foreach ($t in (Get-FailedTests $testXml)) { Add-Summary ("  FAILED TEST: " + $t) }
        }
    }
    return $ok
}

try {
    $version = Get-ProjectVersion
    Add-Summary "Iron Perimeter local build"
    Add-Summary ("Started:      " + (Get-Date -Format "yyyy-MM-dd HH:mm:ss"))
    Add-Summary ("Project:      " + $projectRoot)
    Add-Summary ("Unity wanted: " + $version)
    try { Add-Summary ("Git commit:   " + (& git rev-parse --short HEAD 2>$null)) } catch { Add-Summary "Git commit:   (git not found)" }
    Add-Summary ("Windows:      " + [System.Environment]::OSVersion.VersionString)
    $script:unity = Find-UnityEditor $version

    if (-not $script:unity) {
        $allOk = $false
        Add-Summary ""
        Add-Summary ("FAILED: Unity " + $version + " was not found. Looked in C:\Program Files\Unity\Hub\Editor and the Hub secondary install path.")
        Add-Summary "Fix: install that exact version with the Android module in Unity Hub, or pass -UnityExe `"C:\path\to\Unity.exe`" (or set UNITY_EDITOR)."
        throw "Unity editor not found"
    }
    Add-Summary ("Unity found:  " + $script:unity)
    Write-Host ("Using " + $script:unity)

    if (Test-Path (Join-Path $projectRoot "Temp\UnityLockfile")) {
        Write-Host "Note: Temp\UnityLockfile exists. If the Unity editor has this project open, close it first." -ForegroundColor Yellow
    }

    $ok = Invoke-UnityStep "1. Import and compile" "1-import.log" @("-quit")

    if ($ok -and -not $SkipTests) {
        $xml = Join-Path $logDir "2-editmode-results.xml"
        $ok = Invoke-UnityStep "2. EditMode tests" "2-editmode-tests.log" @("-runTests", "-testPlatform", "EditMode", "-testResults", ('"' + $xml + '"')) $xml
    }

    if ($ok -and $WithPlayMode -and -not $SkipTests) {
        $xml = Join-Path $logDir "2b-playmode-results.xml"
        $ok = Invoke-UnityStep "2b. PlayMode tests" "2b-playmode-tests.log" @("-runTests", "-testPlatform", "PlayMode", "-testResults", ('"' + $xml + '"')) $xml
    }

    if ($ok) {
        $apk = Join-Path $projectRoot $apkRelative
        if (Test-Path $apk) { Remove-Item $apk -Force }
        $ok = Invoke-UnityStep "3. Android debug APK" "3-build-android.log" @("-quit", "-executeMethod", "IronPerimeter.EditorTools.BuildScript.BuildAndroidDebug", "-buildOutput", ('"' + $apk + '"'))
        $buildSummary = Join-Path $projectRoot "Builds\logs\last-build-summary.txt"
        if (-not $ok -and (Test-Path $buildSummary)) {
            Add-Summary ""
            Add-Summary "--- Build script summary ---"
            foreach ($l in (Get-Content $buildSummary)) { Add-Summary ("  " + $l) }
        }
    }
}
catch {
    if ($_.Exception.Message -ne "Unity editor not found") {
        $allOk = $false
        Add-Summary ""
        Add-Summary ("SCRIPT ERROR: " + $_.Exception.Message + " (line " + $_.InvocationInfo.ScriptLineNumber + ")")
    }
}

$apkPath = Join-Path $projectRoot $apkRelative
$final = New-Object System.Collections.Generic.List[string]
$headerCount = if ($script:unity) { 7 } else { 6 }
$final.AddRange($summary.GetRange(0, [Math]::Min($headerCount, $summary.Count)))
$final.Add("")
$final.Add("Steps:")
foreach ($r in $stepResults) { $final.Add("  " + $r) }
if ($allOk -and (Test-Path $apkPath)) {
    $sizeMb = [math]::Round((Get-Item $apkPath).Length / 1MB, 1)
    $final.Add("")
    $final.Add("RESULT: SUCCESS")
    $final.Add("APK: " + $apkPath + " (" + $sizeMb + " MB)")
} else {
    $final.Add("")
    $final.Add("RESULT: FAILED - send this file back: " + $summaryFile)
}
if ($summary.Count -gt $headerCount) { $final.AddRange($summary.GetRange($headerCount, $summary.Count - $headerCount)) }

$final | Set-Content -Path $summaryFile -Encoding UTF8
Copy-Item $summaryFile (Join-Path $projectRoot "Builds\logs\latest-summary.txt") -Force

Write-Host ""
Write-Host "================ SUMMARY ================" -ForegroundColor Cyan
Get-Content $summaryFile | ForEach-Object { Write-Host $_ }
Write-Host "========================================="
Write-Host ("Summary file: " + $summaryFile)
try {
    if ($allOk -and (Test-Path $apkPath)) { Start-Process explorer.exe (Split-Path $apkPath) } else { Start-Process explorer.exe $logDir }
} catch { }

if (-not $NoPause) { Read-Host "Press Enter to close" | Out-Null }
if ($allOk) { exit 0 } else { exit 1 }
