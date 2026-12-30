<#
.SYNOPSIS
    Builds and tests the working tree's changes in a scratch worktree outside the repository, for when
    NextPlayer\bin\Debug is locked by a player the user started.

.DESCRIPTION
    First call: git worktree add --detach <Worktree> HEAD, a junction <Worktree>\packages -> the repository's
    packages, MSBuild restore (DrawingLibrary's PackageReference needs it; the junction alone is not enough).
    Every call: the worktree is reset to the repository's current HEAD (checkout -f), then every changed or untracked
    file of the repository is copied in (deleted ones deleted), except -Exclude. Then -Build and / or -Test run the
    worktree's own player.ps1. The repository's bin and obj folders are never touched.
    -Remove: deletes the junction FIRST (cmd /c rmdir: git worktree remove --force through a junction empties the
    real packages folder), checks that the repository's packages folder kept its entries, then removes the worktree.

    pwsh -NoProfile -File wt-run.ps1 -Worktree C:\Temp\next-player\<task>\wt [-Build] [-Test "<vstest filter>"]
    pwsh -NoProfile -File wt-run.ps1 -Worktree C:\Temp\next-player\<task>\wt -Remove
    Exit code 1 on the first failure.
#>
param(
    [Parameter(Mandatory)][string]$Worktree,
    [switch]$Build,
    [string]$Test,
    [switch]$Remove,
    [string[]]$Exclude = @('Examples/Playlists/All features example.tpl'),
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
)

$ErrorActionPreference = 'Stop'
$wt = $Worktree
$Exclude = @($Exclude | ForEach-Object { $_ -split ',' })   # -File hands 'a,b' over as one string
if ((Resolve-Path $Repo).Path -eq $wt -or $wt.StartsWith($Repo + '\', 'OrdinalIgnoreCase')) { throw "The worktree must lie outside $Repo." }

if ($Remove) {
    if (-not (Test-Path $wt)) { "No worktree at $wt."; exit 0 }
    $before = @(Get-ChildItem "$Repo\packages").Count
    $junction = Join-Path $wt 'packages'
    if (Test-Path $junction) {
        if (-not ((Get-Item $junction -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "$junction is not a junction: not removed." }
        cmd /c rmdir "$junction"
        if ($LASTEXITCODE -or (Test-Path $junction)) { throw "Removing the junction $junction failed." }
    }
    $after = @(Get-ChildItem "$Repo\packages").Count
    if ($after -ne $before -or $after -eq 0) { throw "The repository's packages folder changed: $before -> $after entries." }
    git -C $Repo worktree remove --force $wt
    if ($LASTEXITCODE) { throw 'git worktree remove failed.' }
    "Removed $wt; $Repo\packages still has $after entries."
    exit 0
}

if (-not (Test-Path $wt)) {
    New-Item -ItemType Directory -Force (Split-Path $wt) | Out-Null
    git -C $Repo worktree add --detach $wt HEAD | Out-Host
    if ($LASTEXITCODE) { throw 'git worktree add failed.' }
    cmd /c mklink /J "$wt\packages" "$Repo\packages" | Out-Host
    if ($LASTEXITCODE) { throw 'mklink /J failed.' }
    $msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    & $msbuild "$wt\NextPlayer.sln" -t:restore -p:RestorePackagesConfig=true -v:quiet | Out-Host
    if ($LASTEXITCODE) { throw 'MSBuild restore failed.' }
}

# Reset the worktree's tracked files to HEAD, then copy every changed or new file from the repository
git -C $wt checkout -f --detach (git -C $Repo rev-parse HEAD) | Out-Host
if ($LASTEXITCODE) { throw 'git checkout in the worktree failed.' }
$changed = @(git -C $Repo diff --name-only HEAD) + @(git -C $Repo ls-files --others --exclude-standard)
foreach ($f in $changed) {
    if ($Exclude -contains $f) { continue }
    $src = Join-Path $Repo $f
    $dst = Join-Path $wt $f
    if (Test-Path $src) {
        New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
        Copy-Item $src $dst -Force
    } elseif (Test-Path $dst) {
        Remove-Item $dst -Force
    }
}
Write-Host "Mirrored $($changed.Count) path(s)."

if ($Build) {
    pwsh -NoProfile -File "$wt\.claude\scripts\player.ps1" build
    if ($LASTEXITCODE) { Write-Error "Build in $wt failed ($LASTEXITCODE)."; exit 1 }
}
if ($Test) {
    pwsh -NoProfile -File "$wt\.claude\scripts\player.ps1" test $Test
    if ($LASTEXITCODE) { Write-Error "Tests in $wt failed ($LASTEXITCODE)."; exit 1 }
}
