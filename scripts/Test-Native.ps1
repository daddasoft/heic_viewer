[CmdletBinding()]
param(
    [string] $PublishDirectory,
    [string] $HeicPath,
    [ValidateRange(1, 600)] [int] $TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'
if (-not $PublishDirectory) { $PublishDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) 'artifacts/HeicViewer-NativeAOT' }
$exePath = Join-Path $PublishDirectory 'HeicViewer.Native.exe'
if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) { throw "Native executable not found: $exePath. Publish Native AOT first." }
$exePath = (Resolve-Path -LiteralPath $exePath).Path

# A Native AOT executable has no CLR header. Reject an accidentally packaged managed apphost.
$exeBytes = [IO.File]::ReadAllBytes($exePath)
$peOffset = [BitConverter]::ToInt32($exeBytes, 60)
if ([BitConverter]::ToUInt16($exeBytes, $peOffset + 24) -ne 0x20b) { throw 'Expected a Windows x64 PE executable.' }
$clrOffset = $peOffset + 24 + 112 + 14 * 8
if ([BitConverter]::ToUInt32($exeBytes, $clrOffset) -ne 0) { throw 'Executable has a managed CLR header; expected Native AOT.' }
if (Test-Path -LiteralPath (Join-Path $PublishDirectory 'coreclr.dll')) { throw 'Unexpected CoreCLR runtime in Native AOT output.' }

$processInfo = [Diagnostics.ProcessStartInfo]::new($exePath)
$processInfo.UseShellExecute = $false
$processInfo.CreateNoWindow = $true
$processInfo.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$processInfo.ArgumentList.Add('--self-test')
if ($HeicPath) { $processInfo.ArgumentList.Add((Resolve-Path -LiteralPath $HeicPath).Path) }
$startTime = [DateTime]::UtcNow
$testProcess = [Diagnostics.Process]::Start($processInfo)
try {
    if (-not $testProcess.WaitForExit($TimeoutSeconds * 1000)) {
        $testProcess.Kill($true)
        throw "Native self-tests exceeded $TimeoutSeconds seconds."
    }
    $reportPath = Join-Path (Split-Path -Parent $exePath) 'self-test-result.txt'
    if ((Test-Path -LiteralPath $reportPath) -and (Get-Item -LiteralPath $reportPath).LastWriteTimeUtc -ge $startTime) {
        Get-Content -LiteralPath $reportPath
    }
    else { throw 'Native executable did not write a fresh self-test report.' }
    if ($testProcess.ExitCode -ne 0) { throw "Native self-tests failed (exit $($testProcess.ExitCode))." }
}
finally { $testProcess.Dispose() }
