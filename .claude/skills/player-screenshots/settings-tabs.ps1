<#
.SYNOPSIS
    Screenshots of tabs of the Settings dialog from a -Copy player, without taking the focus.

.DESCRIPTION
    Copies Examples\ into <Out> (the example playlist as committed in HEAD: the working copy may hold the user's
    edits), starts a -Copy player on it (own settings, the user's untouched), opens the settings dialog by Invoke,
    selects each tab by SelectionItemPattern and saves <Out>\<tab>.png with player.ps1 shot -Window Settings, closes
    the dialog and stops the player. No transport button, no key, no SetFocus. Build first; no other recorded player
    may run.

    pwsh -NoProfile -File settings-tabs.ps1 -Out C:\Temp\next-player\<task>\round<N> [-Owner <name>]
        [-Tabs 'Playlist settings','Voice control','Audio output']
#>
param(
    [Parameter(Mandatory)][string]$Out,
    [string]$Owner = 'settings-tabs',
    [string[]]$Tabs = @('Playlist settings', 'Voice control', 'Audio output')
)

$ErrorActionPreference = 'Stop'
$tabNames = @($Tabs | ForEach-Object { $_ -split ',' })   # -File hands 'a,b' over as one string
$shotOut = $Out
$shotOwner = $Owner
. (Join-Path $PSScriptRoot '..\..\tests\ui\smoke-lib.ps1')
$script:Owner = $shotOwner
$repo = $script:Repo

New-Item -ItemType Directory -Force $shotOut | Out-Null
Copy-Item (Join-Path $repo 'Examples') $shotOut -Recurse -Force
$pl = Join-Path $shotOut 'Examples\Playlists\All features example.tpl'
cmd /c "git -C `"$repo`" show `"HEAD:Examples/Playlists/All features example.tpl`" > `"$pl`""
if ($LASTEXITCODE) { throw 'git show of the example failed.' }

try {
    Start-SmokePlayer $pl
    Invoke-Ui -Tip 'Open settings dialog'
    Wait-Window 'Settings'

    foreach ($tab in $tabNames) {
        Select-UiItem -Name $tab -Window 'Settings'
        Start-Sleep -Milliseconds 900
        Save-Shot (Join-Path $shotOut "$($tab -replace ' ', '-').png") -Window 'Settings'
    }

    Close-PlayerDialog 'Settings'
}
finally {
    Stop-SmokePlayer
}
