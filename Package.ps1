[CmdletBinding()]
param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Build.ps1') -OutputDirectory $OutputDirectory
$exe = Join-Path $OutputDirectory 'ScreenOff.exe'
$testReport = Join-Path $OutputDirectory 'self-test.txt'
$test = Start-Process -FilePath $exe -ArgumentList @('--self-test', '--report', ('"' + $testReport + '"')) -WindowStyle Hidden -Wait -PassThru
if ($test.ExitCode -ne 0) { throw "Self-test failed. See $testReport" }
$version = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'VERSION') -Raw).Trim()
$stage = Join-Path $OutputDirectory ('ScreenOff-v' + $version)
if (Test-Path -LiteralPath $stage) { throw "Staging folder already exists: $stage. Choose a fresh OutputDirectory." }
New-Item -ItemType Directory -Path $stage | Out-Null
Copy-Item -LiteralPath $exe -Destination $stage
$excluded = @('.git', 'dist', 'build', '__pycache__', '.pytest_cache')
foreach ($item in Get-ChildItem -LiteralPath $PSScriptRoot -Force) {
    if ($item.Name -notin $excluded -and $item.Extension -notin @('.zip', '.exe', '.log') -and $item.FullName -ne [IO.Path]::GetFullPath($OutputDirectory)) {
        Copy-Item -LiteralPath $item.FullName -Destination $stage -Recurse
    }
}
$manifest = Get-ChildItem -LiteralPath $stage -File -Recurse | Sort-Object FullName | ForEach-Object {
    $relative = $_.FullName.Substring($stage.Length + 1).Replace('\', '/')
    (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $relative
}
[IO.File]::WriteAllLines((Join-Path $stage 'SHA256SUMS.txt'), $manifest, [Text.Encoding]::UTF8)
$zip = Join-Path $OutputDirectory ('ScreenOff-v' + $version + '-portable.zip')
Compress-Archive -LiteralPath $stage -DestinationPath $zip -CompressionLevel Optimal
$sum = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($zip)
[IO.File]::WriteAllText(($zip + '.sha256'), $sum + [Environment]::NewLine, [Text.Encoding]::UTF8)
Write-Output "Package: $zip"
Write-Output $sum
