param([string]$MarkovFolder)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$sw = Join-Path $env:ProgramFiles 'SOLIDWORKS Corp\SOLIDWORKS'
$obj = Join-Path $PSScriptRoot 'obj'
New-Item -Path $obj -ItemType Directory -Force | Out-Null
& "$PSScriptRoot\Brand.ps1" -OutputPath "$obj\Darwin.ico"
& "$framework\csc.exe" /nologo /target:library /platform:x64 /optimize+ /codepage:65001 "/out:$obj\DarwinRibbon.dll" "/link:$sw\SolidWorks.Interop.sldworks.dll" "/link:$sw\SolidWorks.Interop.swcommands.dll" "/link:$sw\SolidWorks.Interop.swconst.dll" "/link:$sw\SolidWorks.Interop.swpublished.dll" "$PSScriptRoot\..\Catalog.cs" "$PSScriptRoot\RibbonAddin.cs" "$PSScriptRoot\Library.cs" "$PSScriptRoot\Index.cs"
if ($LASTEXITCODE) {throw 'Add-in build failed'}
$options = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',
    "/out:$PSScriptRoot\..\..\Darwin Layout.exe",'/define:PALETTE','/r:System.Web.Extensions.dll',
    "/r:$framework\WPF\WindowsBase.dll","/r:$framework\WPF\PresentationFramework.dll",
    "/r:$framework\WPF\PresentationCore.dll",'/r:System.Xaml.dll',
    "/link:$sw\SolidWorks.Interop.sldworks.dll","/link:$sw\SolidWorks.Interop.swcommands.dll",
    "/link:$sw\SolidWorks.Interop.swconst.dll")
$options += "/resource:$obj\DarwinRibbon.dll,DarwinRibbon.dll"
$options += "/win32icon:$obj\Darwin.ico"
if ($MarkovFolder) {
    # Optional offline aggregate for noncommercial builds. Never include a stale file.
    Add-Type -Path (Join-Path $sw 'SolidWorks.Interop.swcommands.dll')
    $enum = [SolidWorks.Interop.swcommands.swCommands_e]
    [Enum]::GetNames($enum) | ForEach-Object {
        $id = [int][Enum]::Parse($enum,$_)
        "$id $_"
    } | Set-Content -LiteralPath "$obj\commands.txt" -Encoding UTF8
    node "$PSScriptRoot\Markov.cjs" (Resolve-Path -LiteralPath $MarkovFolder).Path
    if ($LASTEXITCODE) {throw 'Markov aggregation failed'}
    $options += "/resource:$obj\Markov.csv,Markov.csv"
}
$files = 'Sources.cs','..\Design.cs','..\Catalog.cs','..\Learning.cs','..\SolidWorksLink.cs','Focus.cs','Checks.cs','Setup.cs','SetupChecks.cs','Levels.cs','Library.cs','Index.cs','ButtonSetup.cs' | ForEach-Object {Join-Path $PSScriptRoot $_}
& "$framework\csc.exe" @options @files
if ($LASTEXITCODE) {throw 'Layout build failed'}
