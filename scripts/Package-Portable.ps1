[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')] [string] $Version = '1.0.0',
    [string] $PublishDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $PublishDirectory) { $PublishDirectory = Join-Path $repoRoot 'artifacts/HeicViewer-NativeAOT' }
$outputPath = Join-Path $repoRoot 'artifacts/release'
# A fresh staging directory keeps previous build logs and debug files out of the ZIP.
$stagePath = Join-Path $repoRoot "artifacts/packaging/$([Guid]::NewGuid())/HEIC-Viewer"
New-Item -ItemType Directory -Path (Join-Path $stagePath 'ThirdParty'), $outputPath -Force | Out-Null
foreach ($fileName in @('HeicViewer.Native.exe', 'Magick.Native-Q8-x64.dll', 'ThirdParty/Magick.NET-Notice.txt')) {
    $inputPath = Join-Path $PublishDirectory $fileName
    if (-not (Test-Path -LiteralPath $inputPath -PathType Leaf)) { throw "Missing package input: $inputPath" }
    Copy-Item -LiteralPath $inputPath -Destination (Join-Path $stagePath $fileName)
}
foreach ($documentName in @('README.md', 'LICENSE', 'THIRD_PARTY.md')) {
    Copy-Item -LiteralPath (Join-Path $repoRoot $documentName) -Destination $stagePath
}
$zipPath = Join-Path $outputPath "HeicViewer-NativeAOT-$Version-win-x64.zip"
Compress-Archive -LiteralPath $stagePath -DestinationPath $zipPath -Force
Write-Host "Portable package created: $zipPath"
