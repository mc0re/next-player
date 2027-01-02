# Stages the copy player's recent list for the picture of the "Load a playlist" list, or restores it.
#   pwsh -NoProfile -File recent-list.ps1 -Out <R>            back up once, write the staged list
#   pwsh -NoProfile -File recent-list.ps1 -Out <R> -Restore   put the backup back
# The list is shared by every -Copy run and read each time the list opens. The staged one: a pinned show, the example
# copy (<R>\work\Playlists, from New-HeadPlaylistCopy), two more shows, and one that does not exist ("Not found").
param([Parameter(Mandatory)] [string]$Out, [switch]$Restore)

$ErrorActionPreference = 'Stop'
$file = Join-Path $env:LOCALAPPDATA 'MC\NextPlayer.exe_Url_jktqk5m0rvx4bltoqxsnfbytihevuhhv\RecentPlaylists.xml'
$bak = Join-Path $Out 'RecentPlaylists.backup.xml'

if ($Restore) {
    Copy-Item $bak $file -Force
    'restored'
    return
}

if (-not (Test-Path $bak)) { Copy-Item $file $bak }
$shows = Join-Path $Out 'Theatre\Shows'
New-Item -ItemType Directory -Force $shows | Out-Null
$example = Join-Path $Out 'work\Playlists\All features example.tpl'
foreach ($n in 'The Tempest', 'A Christmas Carol', 'Rehearsal tests') { Copy-Item $example (Join-Path $shows "$n.tpl") -Force }

$xml = @"
<?xml version="1.0"?>
<RecentPlaylists xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <RecentPlaylist Path="$shows\The Tempest.tpl" LastOpened="2026-12-30T18:00:00Z" IsPinned="true" PinnedAt="2026-12-01T10:00:00Z" />
  <RecentPlaylist Path="$example" LastOpened="2026-12-31T21:56:08Z" IsPinned="false" />
  <RecentPlaylist Path="$shows\A Christmas Carol.tpl" LastOpened="2026-12-29T19:00:00Z" IsPinned="false" />
  <RecentPlaylist Path="$shows\Rehearsal tests.tpl" LastOpened="2026-12-28T15:00:00Z" IsPinned="false" />
  <RecentPlaylist Path="$shows\Summer gala.tpl" LastOpened="2026-12-20T15:00:00Z" IsPinned="false" />
</RecentPlaylists>
"@
Set-Content -Path $file -Value $xml -Encoding UTF8
'written'
