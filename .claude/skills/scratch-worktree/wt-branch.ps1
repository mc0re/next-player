<#
.SYNOPSIS
    Builds and tests a worktree that has a task branch checked out (not a mirror of the main tree), beside another
    agent who builds in the main tree.

.DESCRIPTION
    create: git worktree add <Worktree> <Branch> (the branch must not be checked out elsewhere), a junction
            <Worktree>\packages to the repository's packages, MSBuild restore.
    restore: MSBuild restore of the worktree's solution (after a package change).
    build:  MSBuild of the worktree's solution, Debug, with -p:PostBuildEvent= (the GeometryVisualizers post-build
            copies into the user's Documents\Visual Studio 2019\Visualizers; another tree's build must not).
    test:   vstest of both test assemblies of the worktree with Tests.runsettings and a results folder of its own
            (<Worktree>-results), so it does not mix with the main tree's C:\Temp\next-player\TestResults.
    remove: deletes the junction FIRST (cmd /c rmdir: git worktree remove --force through a junction empties the real
            packages folder), checks that packages kept its entries, then git worktree remove. Commit first.

    pwsh -NoProfile -File wt-branch.ps1 create -Worktree C:\Temp\next-player\wt-<task> -Branch feature/<task>
    pwsh -NoProfile -File wt-branch.ps1 build -Worktree C:\Temp\next-player\wt-<task>
    pwsh -NoProfile -File wt-branch.ps1 test -Worktree C:\Temp\next-player\wt-<task> [-Filter "FullyQualifiedName~X"]
    pwsh -NoProfile -File wt-branch.ps1 remove -Worktree C:\Temp\next-player\wt-<task>
    The exit code is MSBuild's or vstest's.
#>
param(
    [Parameter(Mandatory, Position = 0)][ValidateSet('create', 'restore', 'build', 'test', 'remove')][string]$Action,
    [Parameter(Mandatory)][string]$Worktree,
    [string]$Branch,
    [string]$Filter,
    [string]$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
)

$ErrorActionPreference = 'Stop'
$wt = $Worktree
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property installationPath
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\amd64\MSBuild.exe'
$mainRepo = (git -C $Repo rev-parse --path-format=absolute --git-common-dir | Split-Path)

switch ($Action) {
    'create' {
        if (-not $Branch) { throw '-Branch is needed to create a worktree.' }
        if (Test-Path $wt) { throw "$wt exists already." }
        git -C $mainRepo worktree add $wt $Branch | Out-Host
        if ($LASTEXITCODE) { throw 'git worktree add failed.' }
        cmd /c mklink /J "$wt\packages" "$mainRepo\packages" | Out-Host
        if ($LASTEXITCODE) { throw 'mklink /J failed.' }
        & $msbuild "$wt\NextPlayer.sln" -t:restore -p:RestorePackagesConfig=true -v:quiet -nologo
        exit $LASTEXITCODE
    }

    'restore' {
        & $msbuild "$wt\NextPlayer.sln" -t:restore -p:RestorePackagesConfig=true -v:quiet -nologo
        exit $LASTEXITCODE
    }

    'build' {
        & $msbuild "$wt\NextPlayer.sln" '/p:Configuration=Debug' '/p:Platform=Any CPU' '-p:PostBuildEvent=' /m /nologo /v:m /clp:Summary
        exit $LASTEXITCODE
    }

    'test' {
        $vstest = Join-Path $vs 'Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe'
        $arguments = @("$wt\PlayerTests\bin\Debug\PlayerTests.dll", "$wt\VoiceControlLibraryTests\bin\Debug\VoiceControlLibraryTests.dll",
            '/Platform:x64', "/ResultsDirectory:$wt-results", "/Settings:$wt\Tests.runsettings")
        if ($Filter) { $arguments += "/TestCaseFilter:$Filter" }
        & $vstest @arguments
        exit $LASTEXITCODE
    }

    'remove' {
        if (-not (Test-Path $wt)) { "No worktree at $wt."; exit 0 }
        $before = @(Get-ChildItem "$mainRepo\packages").Count
        $junction = Join-Path $wt 'packages'
        if (Test-Path $junction) {
            if (-not ((Get-Item $junction -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "$junction is not a junction: not removed." }
            cmd /c rmdir "$junction"
            if ($LASTEXITCODE -or (Test-Path $junction)) { throw "Removing the junction $junction failed." }
        }
        $after = @(Get-ChildItem "$mainRepo\packages").Count
        if ($after -ne $before -or $after -eq 0) { throw "The repository's packages folder changed: $before -> $after entries." }
        git -C $mainRepo worktree remove $wt
        if ($LASTEXITCODE) { throw 'git worktree remove failed (uncommitted changes? commit them, or look before --force).' }
        "Removed $wt; $mainRepo\packages still has $after entries."
        exit 0
    }
}
