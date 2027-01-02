<#
.SYNOPSIS
    Compiles a review harness of this folder (StressMgr.cs or a scratch copy) against the current build, x86.

.DESCRIPTION
    Copies PlayerTests\bin\Debug of the tree given by -Repo (default: the tree this skill lives in; a worktree's own
    copy builds against that worktree) into <Out>\bin - a copy, so a running harness locks nothing of the build -,
    takes PlayerTests.dll.config as <name>.exe.config (binding redirects, legacyUnhandledExceptionPolicy) and compiles
    with the Roslyn csc of Visual Studio. Build the solution first. Plays nothing.

    pwsh -NoProfile -File build-harness.ps1 -Out C:\Temp\next-player\<task>\round<N>\harness [-Source <file.cs>] [-Repo <tree>]
    Then: <Out>\bin\StressMgr.exe [all|stress|cues|missing|fades] [rounds] [seed]
    Exit code 0 when the exe was built.
#>
param(
    [Parameter(Mandatory)][string]$Out,
    [string]$Source = (Join-Path $PSScriptRoot 'StressMgr.cs'),
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
)

$ErrorActionPreference = 'Stop'
$name = [IO.Path]::GetFileNameWithoutExtension($Source)
$bin = Join-Path $Out 'bin'
$tests = Join-Path $Repo 'PlayerTests\bin\Debug'
if (-not (Test-Path (Join-Path $tests 'PlayerTests.dll'))) { throw "No build in ${tests}: build the solution first." }

New-Item -ItemType Directory -Force $bin | Out-Null
Copy-Item (Join-Path $tests '*.dll') $bin -Force
Copy-Item (Join-Path $tests 'PlayerTests.dll.config') (Join-Path $bin "$name.exe.config") -Force

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$csc = Join-Path (Split-Path $msbuild) 'Roslyn\csc.exe'
if (-not (Test-Path $csc)) { throw "csc not found at $csc" }

$fw = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$refs = @('Common.dll', 'AudioChannelLibrary.dll', 'AudioPlayerLibrary.dll', 'PlayerActions.dll', 'PlayerTests.dll',
    'Serilog.dll') | ForEach-Object { "-r:$(Join-Path $bin $_)" }
$frameworkRefs = @('Facades\netstandard.dll', 'System.dll', 'System.Core.dll', 'WindowsBase.dll') |
    ForEach-Object { "-r:$(Join-Path $fw $_)" }

& $csc -nologo -platform:x86 -out:"$bin\$name.exe" @refs @frameworkRefs $Source
if ($LASTEXITCODE -ne 0) { Write-Error "csc failed ($LASTEXITCODE)."; exit 1 }
"built $bin\$name.exe"
