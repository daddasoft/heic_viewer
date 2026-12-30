[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version = '1.0.0',
    [string] $WixBinPath,
    [string] $PublishDirectory,
    [switch] $SkipPublish
)

$ErrorActionPreference = 'Stop'
$versionParts = $Version.Split('.') | ForEach-Object { [int] $_ }
if ($versionParts[0] -gt 255 -or $versionParts[1] -gt 255 -or $versionParts[2] -gt 65535) {
    throw 'MSI versions must use major.minor.build with major/minor <= 255 and build <= 65535.'
}
$repoRoot = Split-Path -Parent $PSScriptRoot
$licenseRtf = Join-Path $repoRoot 'installer/License.rtf'
if (-not $WixBinPath) {
    $candleCommand = Get-Command candle.exe -ErrorAction SilentlyContinue
    if ($candleCommand) { $WixBinPath = Split-Path -Parent $candleCommand.Source }
    else {
        $possiblePaths = @()
        if ($env:WIX) { $possiblePaths += Join-Path $env:WIX 'bin' }
        foreach ($basePath in @(${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
            if ($basePath) {
                $possiblePaths += Get-ChildItem -LiteralPath $basePath -Directory -Filter 'WiX Toolset v3*' -ErrorAction SilentlyContinue |
                    Sort-Object Name -Descending | ForEach-Object { Join-Path $_.FullName 'bin' }
            }
        }
        $WixBinPath = $possiblePaths | Where-Object {
            (Test-Path -LiteralPath (Join-Path $_ 'candle.exe')) -and (Test-Path -LiteralPath (Join-Path $_ 'light.exe'))
        } | Select-Object -First 1
    }
}
if (-not $WixBinPath) { throw 'WiX 3 was not found. Provide -WixBinPath with the folder containing candle.exe and light.exe.' }
$candlePath = Join-Path $WixBinPath 'candle.exe'
$lightPath = Join-Path $WixBinPath 'light.exe'
$uiExtension = Join-Path $WixBinPath 'WixUIExtension.dll'
foreach ($toolPath in @($candlePath, $lightPath, $uiExtension)) {
    if (-not (Test-Path -LiteralPath $toolPath -PathType Leaf)) { throw "Missing WiX 3 tool: $toolPath" }
}
$sourcePath = if ($PublishDirectory) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($PublishDirectory) } else { Join-Path $repoRoot 'artifacts/HeicViewer-NativeAOT-Portable' }
if (-not $SkipPublish) {
    if (-not $PublishDirectory) { $sourcePath = Join-Path $repoRoot 'artifacts/HeicViewer-NativeAOT' }
    & dotnet publish (Join-Path $repoRoot 'src/HeicViewer.Native/HeicViewer.Native.csproj') -c Release -o $sourcePath "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw "Native AOT publish failed (exit $LASTEXITCODE)." }
}
foreach ($name in @('HeicViewer.Native.exe', 'Magick.Native-Q8-x64.dll', 'ThirdParty/Magick.NET-Notice.txt')) {
    if (-not (Test-Path -LiteralPath (Join-Path $sourcePath $name) -PathType Leaf)) { throw "Missing installer input: $name. Run without -SkipPublish to build the app." }
}
foreach ($documentName in @('README.md', 'LICENSE', 'THIRD_PARTY.md')) {
    Copy-Item -LiteralPath (Join-Path $repoRoot $documentName) -Destination (Join-Path $sourcePath $documentName) -Force
}
& (Join-Path $PSScriptRoot 'Update-InstallerLicense.ps1')
$outputPath = Join-Path $repoRoot 'artifacts/installer'
$objectPath = Join-Path $outputPath 'wix-obj'
New-Item -ItemType Directory -Path $objectPath -Force | Out-Null
$wixObject = Join-Path $objectPath 'HeicViewer.wixobj'
$msiPath = Join-Path $outputPath "HeicViewer-$Version-x64.msi"
& $candlePath -nologo -arch x64 "-dAppVersion=$Version" "-dAppSource=$sourcePath" "-dLicenseRtf=$licenseRtf" -out $wixObject (Join-Path $repoRoot 'installer/HeicViewer.wxs')
if ($LASTEXITCODE -ne 0) { throw "WiX candle failed (exit $LASTEXITCODE)." }
# ICE91 warns about profile folders in packages that might be installed per-machine.
# This package explicitly installs per-user only. Keep all other ICE validation enabled.
& $lightPath -nologo -sice:ICE91 -ext $uiExtension -out $msiPath $wixObject
if ($LASTEXITCODE -ne 0) { throw "WiX light failed (exit $LASTEXITCODE)." }
if (-not (Test-Path -LiteralPath $msiPath -PathType Leaf)) { throw "MSI not created: $msiPath" }
Write-Host "MSI created: $msiPath"
