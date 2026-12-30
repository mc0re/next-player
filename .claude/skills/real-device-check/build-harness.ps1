<#
.SYNOPSIS
    Compiles one harness of this folder (or a copy of one) against the current build, x86, into <Out>\bin.

.DESCRIPTION
    Copies PlayerTests\bin\Debug\*.dll and NextPlayer.exe into <Out>\bin (a copy: a running harness locks what it
    loaded), writes <name>.exe.config from the <startup> and <runtime> of NextPlayer.exe.config (binding redirects,
    legacyUnhandledExceptionPolicy) and compiles with the Roslyn csc of Visual Studio. Build the solution first.
    Compiling plays nothing; running the exe is the device check (see SKILL.md before running anything).

    pwsh -NoProfile -File build-harness.ps1 -Source <harness.cs> -Out <C:\Temp\next-player\<task>\round<N>\harness>
    Exit code 0 when the exe was built.
#>
param(
    [Parameter(Mandatory)][string]$Source,
    [Parameter(Mandatory)][string]$Out,
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
)

$ErrorActionPreference = 'Stop'
$name = [IO.Path]::GetFileNameWithoutExtension($Source)
$bin = Join-Path $Out 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null
Copy-Item (Join-Path $Repo 'PlayerTests\bin\Debug\*.dll') $bin -Force
Copy-Item (Join-Path $Repo 'NextPlayer\bin\Debug\NextPlayer.exe') $bin -Force

# The exe config: <startup> and <runtime> of the player's generated config
$player = New-Object Xml.XmlDocument
$player.Load((Join-Path $Repo 'NextPlayer\bin\Debug\NextPlayer.exe.config'))
$cfg = New-Object Xml.XmlDocument
$root = $cfg.AppendChild($cfg.CreateElement('configuration'))
foreach ($section in 'startup', 'runtime') {
    $node = $player.SelectSingleNode("/configuration/$section")
    if (-not $node) { throw "NextPlayer.exe.config has no <$section>." }
    $root.AppendChild($cfg.ImportNode($node, $true)) | Out-Null
}
$cfg.Save((Join-Path $bin "$name.exe.config"))

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$csc = Join-Path (Split-Path $msbuild) 'Roslyn\csc.exe'
if (-not (Test-Path $csc)) { throw "csc not found at $csc" }
$fw = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$refs = @('AudioChannelLibrary.dll', 'Common.dll', 'PlayerTests.dll', 'AudioPlayerLibrary.dll', 'NAudio.Core.dll',
    'NAudio.Asio.dll', 'NAudio.Wasapi.dll', 'NAudio.WinMM.dll', 'NextPlayer.exe') | ForEach-Object { "-r:$(Join-Path $bin $_)" }
& $csc -nologo -platform:x86 -out:"$bin\$name.exe" @refs "-r:$fw\Facades\netstandard.dll" "-r:$fw\WindowsBase.dll" "-r:$fw\System.dll" $Source
if ($LASTEXITCODE -ne 0) { Write-Error "csc failed ($LASTEXITCODE)."; exit 1 }
"built $bin\$name.exe"
