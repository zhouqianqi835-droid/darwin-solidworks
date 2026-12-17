# Supply the HTML page for swCommands_e from the local 2025 swcommands.chm.
param([Parameter(Mandatory=$true)][string]$HelpPage)
$ErrorActionPreference = 'Stop'
$sw = Join-Path $env:ProgramFiles 'SOLIDWORKS Corp\SOLIDWORKS'
Add-Type -Path (Join-Path $sw 'SolidWorks.Interop.swcommands.dll')
$enum = [SolidWorks.Interop.swcommands.swCommands_e]
$obj = Join-Path $PSScriptRoot 'obj'
New-Item -Path $obj -ItemType Directory -Force | Out-Null
$symbols = Join-Path $obj 'commands.txt'
[Enum]::GetNames($enum) | ForEach-Object {
    $id = [int][Enum]::Parse($enum,$_)
    "$id $_"
} | Set-Content -LiteralPath $symbols -Encoding UTF8
node "$PSScriptRoot\index.cjs" $HelpPage $symbols
if ($LASTEXITCODE) {throw 'Could not rebuild the toolbar index'}
