$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$sw = Join-Path $env:ProgramFiles 'SOLIDWORKS Corp\SOLIDWORKS'
$options = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',
    "/out:$PSScriptRoot\..\..\Darwin Focus.exe",'/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll',
    "/link:$sw\SolidWorks.Interop.sldworks.dll","/link:$sw\SolidWorks.Interop.swcommands.dll")
& "$framework\csc.exe" @options "$PSScriptRoot\..\Catalog.cs" "$PSScriptRoot\..\Learning.cs" "$PSScriptRoot\Focus.cs" "$PSScriptRoot\Checks.cs" "$PSScriptRoot\Library.cs" "$PSScriptRoot\Index.cs"
if ($LASTEXITCODE) { throw 'Native build failed' }
