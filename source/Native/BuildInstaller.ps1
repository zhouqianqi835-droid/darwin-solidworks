# Full, noncommercial classroom build. The MSI input list is explicit in Darwin.wxs.
param(
    [Parameter(Mandatory=$true)][string]$WixBin,
    [Parameter(Mandatory=$true)][string]$MarkovFolder
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$wix = (Resolve-Path -LiteralPath $WixBin).Path
$obj = Join-Path $PSScriptRoot 'obj'
$out = Join-Path $root 'Darwin-Setup.msi'
& "$PSScriptRoot\BuildLayout.ps1" -MarkovFolder $MarkovFolder
$tests = Join-Path $obj 'installer-tests'
New-Item -ItemType Directory -Path $tests -Force | Out-Null
$p = Start-Process -FilePath "$root\Darwin Layout.exe" -ArgumentList '--test',('"{0}"' -f $tests) -WindowStyle Hidden -PassThru -Wait
$results = Get-Content -LiteralPath "$tests\setup-tests.txt" -Raw
Write-Output $results
if ($p.ExitCode -ne 0 -or $results -notmatch 'Embedded Markov: True') { throw 'Classroom app checks failed' }
& "$wix\candle.exe" -nologo -arch x64 "-dRoot=$root" "-dIcon=$obj\Darwin.ico" -out "$obj\Darwin.wixobj" "$PSScriptRoot\Darwin.wxs"
if ($LASTEXITCODE) { throw 'Installer compilation failed' }
# This package is intentionally per-user only. No all-users option is offered.
& "$wix\light.exe" -nologo -spdb -ext "$wix\WixUIExtension.dll" -cultures:en-us -out $out "$obj\Darwin.wixobj"
if ($LASTEXITCODE) { throw 'Installer validation failed' }
Get-FileHash -Algorithm SHA256 -LiteralPath $out
