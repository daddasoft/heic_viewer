[CmdletBinding()]
param(
    [string] $SourcePath,
    [string] $OutputPath
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $SourcePath) { $SourcePath = Join-Path $repoRoot 'LICENSE' }
if (-not $OutputPath) { $OutputPath = Join-Path $repoRoot 'installer/License.rtf' }
$SourcePath = (Resolve-Path -LiteralPath $SourcePath).Path
$OutputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
if ([string]::Equals($SourcePath, $OutputPath, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'RTF output must be a different file from the source license.'
}

$licenseText = [IO.File]::ReadAllText($SourcePath).Replace("`r`n", "`n").Replace("`r", "`n")
$body = [Text.StringBuilder]::new()
foreach ($character in $licenseText.ToCharArray()) {
    switch ([int] $character) {
        92  { [void] $body.Append('\\') }
        123 { [void] $body.Append('\{') }
        125 { [void] $body.Append('\}') }
        10  { [void] $body.Append("\par`n") }
        9   { [void] $body.Append('\tab ') }
        default {
            $code = [int] $character
            if ($code -gt 127) {
                # RTF Unicode escapes use signed UTF-16 code units.
                if ($code -gt 32767) { $code -= 65536 }
                [void] $body.Append('\u').Append($code).Append('?')
            }
            else { [void] $body.Append($character) }
        }
    }
}
$rtf = '{\rtf1\ansi\ansicpg1252\deff0\uc1{\fonttbl{\f0\fswiss Segoe UI;}}\viewkind4\pard\sa120\f0\fs20' + "`n" + $body.ToString() + '}' + "`n"
[IO.File]::WriteAllText($OutputPath, $rtf, [Text.ASCIIEncoding]::new())
Write-Host "Installer license generated from LICENSE: $OutputPath"
