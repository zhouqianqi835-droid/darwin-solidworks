$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$sw = Join-Path $env:ProgramFiles 'SOLIDWORKS Corp\SOLIDWORKS'
$options = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',
    "/out:$PSScriptRoot\..\Darwin Sync.exe",'/define:PALETTE','/r:System.Web.Extensions.dll',
    "/r:$framework\WPF\WindowsBase.dll","/r:$framework\WPF\PresentationFramework.dll",
    "/r:$framework\WPF\PresentationCore.dll",'/r:System.Xaml.dll',
    "/link:$sw\SolidWorks.Interop.sldworks.dll","/link:$sw\SolidWorks.Interop.swcommands.dll",
    "/link:$sw\SolidWorks.Interop.swconst.dll")
$files = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | Select-Object -ExpandProperty FullName
& "$framework\csc.exe" @options @files "$PSScriptRoot\Native\Focus.cs" "$PSScriptRoot\Native\Checks.cs" "$PSScriptRoot\Native\Library.cs" "$PSScriptRoot\Native\Index.cs"
if ($LASTEXITCODE) { throw 'Build failed' }
& "$framework\csc.exe" /nologo /target:library /platform:x64 /optimize+ /codepage:65001 "/out:$PSScriptRoot\..\DarwinRibbon.dll" "/link:$sw\SolidWorks.Interop.sldworks.dll" "/link:$sw\SolidWorks.Interop.swcommands.dll" "/link:$sw\SolidWorks.Interop.swconst.dll" "/link:$sw\SolidWorks.Interop.swpublished.dll" "$PSScriptRoot\Catalog.cs" "$PSScriptRoot\Native\RibbonAddin.cs" "$PSScriptRoot\Native\Library.cs" "$PSScriptRoot\Native\Index.cs"
if ($LASTEXITCODE) { throw 'Ribbon build failed' }
