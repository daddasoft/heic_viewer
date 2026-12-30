[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?$')]
    [string] $Version = '1.0.0',
    [string] $CompilerPath,
    [switch] $SkipPublish
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot 'src/HeicViewer.Native/HeicViewer.Native.csproj'
$publishPath = Join-Path $repoRoot 'artifacts/HeicViewer-NativeAOT'
$portablePath = Join-Path $repoRoot 'artifacts/HeicViewer-NativeAOT-Portable'
$outputPath = Join-Path $repoRoot 'artifacts/installer'
$installerScript = Join-Path $repoRoot 'installer/HeicViewer.iss'

if (-not $CompilerPath) {
    $compilerCommand = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($compilerCommand) { $CompilerPath = $compilerCommand.Source }
    else {
        $candidates = foreach ($basePath in @($env:ProgramFiles, ${env:ProgramFiles(x86)}, (Join-Path $env:LOCALAPPDATA 'Programs'))) {
            if ($basePath) {
                Join-Path $basePath 'Inno Setup 7/ISCC.exe'
                Join-Path $basePath 'Inno Setup 6/ISCC.exe'
            }
        }
        $CompilerPath = $candidates | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    }
}
if (-not $CompilerPath -or -not (Test-Path -LiteralPath $CompilerPath -PathType Leaf)) {
    throw 'Inno Setup compiler not found. Install it with: winget install --id JRSoftware.InnoSetup.7 -e -s winget -i. Or provide -CompilerPath C:\path\to\ISCC.exe.'
}
$CompilerPath = (Resolve-Path -LiteralPath $CompilerPath).Path

if (-not $SkipPublish) {
    & dotnet publish $projectPath -c Release -o $publishPath "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "Native AOT publish failed (exit $LASTEXITCODE)." }
    $sourcePath = $publishPath
}
else { $sourcePath = $portablePath }

foreach ($fileName in @('HeicViewer.Native.exe', 'Magick.Native-Q8-x64.dll', 'ThirdParty/Magick.NET-Notice.txt')) {
    if (-not (Test-Path -LiteralPath (Join-Path $sourcePath $fileName) -PathType Leaf)) {
        throw "Missing installer input: $fileName. Run this script without -SkipPublish to build the app first."
    }
}
# Keep the packaged usage instructions current even when using the existing portable build.
foreach ($documentName in @('README.md', 'LICENSE', 'THIRD_PARTY.md')) {
    Copy-Item -LiteralPath (Join-Path $repoRoot $documentName) -Destination (Join-Path $sourcePath $documentName) -Force
}
New-Item -ItemType Directory -Path $outputPath -Force | Out-Null
& $CompilerPath "/DAppVersion=$Version" "/DAppSource=$sourcePath" "/DInstallerOutput=$outputPath" $installerScript
if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed (exit $LASTEXITCODE)." }
$installerPath = Join-Path $outputPath "HeicViewer-Setup-$Version-x64.exe"
if (-not (Test-Path -LiteralPath $installerPath -PathType Leaf)) { throw "Compiler did not create the expected installer: $installerPath" }
Write-Host "Installer created: $installerPath"
