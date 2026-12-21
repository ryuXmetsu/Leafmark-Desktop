param(
    [ValidateSet("win-x64", "win-arm64")][string]$TargetRid = "win-x64",
    [string]$PublishDir = "publish",
    [string]$OutputDir = "installer-output"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publish = (Resolve-Path (Join-Path $root $PublishDir)).Path
if (!(Test-Path (Join-Path $publish "LeafmarkDesktop.exe"))) {
    throw "Publish LeafmarkDesktop.exe before building the installer."
}
$output = Join-Path $root $OutputDir
New-Item -ItemType Directory -Force $output | Out-Null
$output = (Resolve-Path $output).Path
$version = ([xml](Get-Content (Join-Path $root "LeafmarkDesktop.csproj") -Raw)).Project.PropertyGroup.Version
$compiler = Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
if (!$compiler) {
    $programFilesX86 = [Environment]::GetFolderPath("ProgramFilesX86")
    $compiler = @(
        "$programFilesX86\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (!$compiler) { throw "Install Inno Setup 6.3 or newer to build the installer." }
& $compiler "/DAppVersion=$version" "/DTargetRid=$TargetRid" "/DPublishDir=$publish" "/DOutputDir=$output" (Join-Path $PSScriptRoot "LeafmarkDesktop.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed with exit code $LASTEXITCODE." }
