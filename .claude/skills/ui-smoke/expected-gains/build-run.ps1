# Compiles DistGains.cs (beside this script) against PlayerTests\bin\Debug and writes the static 3D gains per output
# for the fall-offs 3, 6, 12 and 18 dB into <Out>\gains-<dB>.txt. The gains-*.txt beside this script are the
# reference of 2026-12-27 (S26 to S30 of the smoke test take their expected levels from gains-12.txt, section "Smoke
# expectations"); compare a new run with them. No sound, no player. Build the solution first.
# pwsh -NoProfile -File build-run.ps1 [-Out C:\Temp\next-player\dist-gains]
param([string]$Out = 'C:\Temp\next-player\dist-gains',
      [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path)

$ErrorActionPreference = 'Stop'
$dir = "$Out\bin"
$bin = Join-Path $Repo 'PlayerTests\bin\Debug'
New-Item -ItemType Directory -Force $dir | Out-Null
Copy-Item "$bin\*.dll" $dir -Force
Copy-Item "$bin\PlayerTests.dll.config" "$dir\DistGains.exe.config" -Force

$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$csc = Join-Path (Split-Path $msbuild) 'Roslyn\csc.exe'
$ref = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$refs = @('AudioChannelLibrary', 'Common', 'RoomDivisionLibrary', 'PlayerTests', 'NAudio.Core') | ForEach-Object { "-r:$dir\$_.dll" }
& $csc -nologo -platform:x86 -out:"$dir\DistGains.exe" @refs "-r:$ref\WindowsBase.dll" "-r:$ref\Facades\netstandard.dll" "-r:$ref\System.dll" "-r:$ref\System.Core.dll" (Join-Path $PSScriptRoot 'DistGains.cs')
if ($LASTEXITCODE) { Write-Error "csc failed ($LASTEXITCODE)."; exit 1 }
foreach ($f in 3, 6, 12, 18) { & "$dir\DistGains.exe" $f | Out-File "$Out\gains-$f.txt" -Encoding utf8 }
Get-ChildItem "$Out\gains-*.txt" | Select-Object Name, Length
