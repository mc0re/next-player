# Copies the skin sources a render needs into one folder: <Src>\Skins (NextPlayer\Skins\*.xaml and
# WpfTemplates\Skins\Colors.xaml) and <Src>\Tps (NextPlayer\Resources\Skins\*.tps).
# Make one folder per side of a before/after comparison (the "before" side from a copy of the old tree).
param([string]$Src, [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path)
New-Item -ItemType Directory -Force "$Src\Skins", "$Src\Tps" | Out-Null
Copy-Item "$Repo\NextPlayer\Skins\*.xaml" "$Src\Skins" -Force
Copy-Item "$Repo\WpfTemplates\Skins\Colors.xaml" "$Src\Skins" -Force
Copy-Item "$Repo\NextPlayer\Resources\Skins\*.tps" "$Src\Tps" -Force
"${Src}: $(@(Get-ChildItem "$Src\Skins").Count) dictionaries, $(@(Get-ChildItem "$Src\Tps").Count) skins"
