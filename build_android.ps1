param(
    [ValidateSet("setup", "debug", "release", "all")]
    [string]$Mode = "debug",
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.0.40f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$ProjectPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$LogDir = Join-Path $ProjectPath "Builds\Logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $ProjectPath "Builds\Android") | Out-Null

if (-not (Test-Path $UnityPath)) {
    Write-Error "Unity 6 LTS not found at '$UnityPath'. Pass -UnityPath <path-to-Unity.exe>."
}

function Invoke-UnityMethod([string]$Method, [string]$LogFile) {
    Write-Host ">>> Running $Method"
    $proc = Start-Process -FilePath $UnityPath -Wait -PassThru -NoNewWindow -ArgumentList @(
        "-batchmode", "-quit", "-nographics",
        "-projectPath", "`"$ProjectPath`"",
        "-buildTarget", "Android",
        "-executeMethod", $Method,
        "-logFile", "`"$LogFile`""
    )
    if ($proc.ExitCode -ne 0) {
        throw "Unity exited with code $($proc.ExitCode). Check $LogFile"
    }
}

if ($Mode -eq "setup" -or $Mode -eq "debug" -or $Mode -eq "release" -or $Mode -eq "all") {
    Invoke-UnityMethod "Mumbai.Editor.MumbaiProjectBuilder.BuildEntireProject" (Join-Path $LogDir "setup.log")
}
if ($Mode -eq "debug" -or $Mode -eq "all") {
    Invoke-UnityMethod "Mumbai.Editor.MumbaiAndroidBuildPipeline.BuildDebugAPK" (Join-Path $LogDir "build_debug.log")
}
if ($Mode -eq "release" -or $Mode -eq "all") {
    Invoke-UnityMethod "Mumbai.Editor.MumbaiAndroidBuildPipeline.BuildReleaseAPK" (Join-Path $LogDir "build_release.log")
}

Get-ChildItem (Join-Path $ProjectPath "Builds\Android") -ErrorAction SilentlyContinue
