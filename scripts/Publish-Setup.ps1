param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "1.0.0",
    [string]$BackendUrl = "",
    [bool]$IncludeBackend = $false
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$artifactsDir = Join-Path $root "artifacts"
$publishDir = Join-Path $artifactsDir "publish"
$appPublishDir = Join-Path $publishDir "MiniGuard"
$backendPublishDir = Join-Path $publishDir "HysBackend"
$installerDir = Join-Path $artifactsDir "installer"
$issPath = Join-Path $root "installer\MiniGuard.iss"
$defaultsDir = Join-Path $appPublishDir "Config"
$defaultsPath = Join-Path $defaultsDir "settings.defaults.json"

New-Item -ItemType Directory -Force -Path $artifactsDir, $publishDir, $installerDir | Out-Null
if (Test-Path $appPublishDir) { Remove-Item -Recurse -Force $appPublishDir }
if (Test-Path $backendPublishDir) { Remove-Item -Recurse -Force $backendPublishDir }

dotnet publish (Join-Path $root "MiniGuard.csproj") `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    /p:PublishSingleFile=true `
    /p:IncludeNativeLibrariesForSelfExtract=true `
    /p:DebugType=None `
    /p:DebugSymbols=false `
    -o $appPublishDir

if ($IncludeBackend) {
    dotnet publish (Join-Path $root "HysBackend\HysBackend.csproj") `
        -c $Configuration `
        -r $Runtime `
        --self-contained true `
        /p:PublishSingleFile=true `
        /p:IncludeNativeLibrariesForSelfExtract=true `
        /p:DebugType=None `
        /p:DebugSymbols=false `
        -o $backendPublishDir

    $backendTargetDir = Join-Path $appPublishDir "Backend"
    New-Item -ItemType Directory -Force -Path $backendTargetDir | Out-Null
    Copy-Item -Path (Join-Path $backendPublishDir "*") -Destination $backendTargetDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $defaultsDir | Out-Null
if ([string]::IsNullOrWhiteSpace($BackendUrl)) {
    if ($IncludeBackend) {
        $BackendUrl = "http://localhost:5055"
    }
}

$defaultSettings = @{
    AutoQuarantineMalicious = $true
    StartWithWindows = $true
    StartAgentOnLaunch = $true
    WatchedFolders = @()
    BackendBaseUrl = $BackendUrl
    StoreName = "HYS Main Store"
    Location = $env:COMPUTERNAME
    DeviceId = ""
    DeviceKey = ""
    LastSuccessfulHeartbeatAt = $null
} | ConvertTo-Json -Depth 4

Set-Content -Path $defaultsPath -Value $defaultSettings -Encoding ASCII

$issContent = Get-Content $issPath -Raw
$issContent = $issContent -replace '#define MyAppVersion ".*"', "#define MyAppVersion `"$Version`""
Set-Content -Path $issPath -Value $issContent -Encoding ASCII

$isccCandidates = @(
    (Get-Command ISCC -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -Unique

$isccCandidates = @($isccCandidates)

if ($isccCandidates.Count -gt 0) {
    & $isccCandidates[0] $issPath
}
else {
    Write-Host "Inno Setup bulunamadi. Publish ciktilari hazirlandi:"
    Write-Host "  $appPublishDir"
    if ($IncludeBackend) {
        Write-Host "  $(Join-Path $appPublishDir 'Backend')"
    }
    Write-Host "Installer derlemek icin Inno Setup 6 kurup tekrar bu scripti calistirin."
}
