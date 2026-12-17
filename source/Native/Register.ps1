# Run manually from an elevated Windows PowerShell session with SOLIDWORKS closed.
[CmdletBinding()]
param([switch]$Remove)
$ErrorActionPreference = 'Stop'
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Registration needs administrator rights. Use an elevated PowerShell window.'
}
if (Get-Process -Name SLDWORKS -ErrorAction SilentlyContinue) {
    throw 'Restore your original tabs, save your work and close SOLIDWORKS before registering or unregistering.'
}
$regasm = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe'
$folder = Join-Path $env:ProgramW6432 'Darwin Focus'
$installed = Join-Path $folder 'DarwinRibbon.dll'
if ($Remove) {
    if (!(Test-Path -LiteralPath $installed)) {throw 'No installed DarwinRibbon.dll was found.'}
    & $regasm /nologo /unregister $installed
    if ($LASTEXITCODE) {throw 'Could not unregister the add-in.'}
    Write-Output 'Darwin Focus unregistered. The inactive DLL stays in Program Files.'
} else {
    $source = (Resolve-Path -LiteralPath "$PSScriptRoot\..\..\DarwinRibbon.dll").Path
    if (!(Test-Path -LiteralPath $folder)) {New-Item -ItemType Directory -Path $folder | Out-Null}
    if ((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected linked install folder.' }
    if (Test-Path -LiteralPath $installed) {
        if ((Get-Item -LiteralPath $installed).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected linked target.' }
        if ((Get-FileHash -LiteralPath $installed).Hash -ne (Get-FileHash -LiteralPath $source).Hash) {
            throw 'An earlier build is present. Unregister it first and move the inactive DLL before upgrading.'
        }
    } else {Copy-Item -LiteralPath $source -Destination $installed}
    & $regasm /nologo /codebase $installed
    if ($LASTEXITCODE) {throw 'Could not register the add-in.'}
    Write-Output 'Registered. Enable Darwin Focus from Tools > Add-Ins inside SOLIDWORKS 2025.'
}
