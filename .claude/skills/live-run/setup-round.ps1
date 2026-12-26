# Makes the playlists of a live-run round from a fresh copy of the repository's Examples folder (never edits it):
#   <Round>\Examples\Playlists\All features example.tpl   PowerPoint and the two text actions disabled
#   <Round>\missing\...\Missing files.tpl                 "Love letters" and "Laughter" point at files that do not
#                                                          exist; "Laughter follower" a dependant of "Laughter"
#   <Round>\variants\...\Variants.tpl                     "Love letters" and its two effects disabled; "Flute
#                                                          companion" a parallel 0.5 s after "Flute music"
param([Parameter(Mandatory)][string]$Round, [string]$Repo = 'C:\Dev\next-player')
$ns = 'http://nextplayer.nikitins.dk'
$noShow = 'Show PowerPoint slide', 'Show text line after 10 seconds', 'Hide text by the end'


function Copy-Examples([string]$To) {
    # The playlist comes from the last commit: the working tree's copy may hold edits of a player run on it.
    New-Item -ItemType Directory -Force $To | Out-Null
    Copy-Item -Recurse -Force "$Repo\Examples" $To
    Remove-Item "$To\Examples\Playlists\*.bak" -ErrorAction Ignore
    $tpl = "$To\Examples\Playlists\All features example.tpl"
    cmd /c "git -C `"$Repo`" show `"HEAD:Examples/Playlists/All features example.tpl`" > `"$tpl`""
    if ($LASTEXITCODE) { throw 'git show of the example failed.' }
    $tpl
}


$changed = git -C $Repo status --short -- Examples
if ($changed) { Write-Warning "The repository's Examples differ from HEAD (a player run saved into them?):`n$changed" }


function Edit-Playlist([string]$Path, [string]$SaveAs, [scriptblock]$Change) {
    $doc = New-Object System.Xml.XmlDocument
    $doc.PreserveWhitespace = $true
    $doc.Load($Path)
    $m = New-Object System.Xml.XmlNamespaceManager($doc.NameTable)
    $m.AddNamespace('n', $ns)
    $item = { param($Name) $x = $doc.SelectSingleNode("//n:Items/n:PlayerAction[n:Name='$Name']", $m); if (-not $x) { throw "No item '$Name'." }; $x }
    & $Change $doc $m $item
    $doc.Save($SaveAs)
    if ($SaveAs -ne $Path) { Remove-Item $Path }
    $SaveAs
}


function Set-Disabled($m, $item, [string[]]$Names) {
    foreach ($n in $Names) { (& $item $n).SelectSingleNode('n:IsEnabled', $m).InnerText = 'false' }
}


$main = Copy-Examples $Round
Edit-Playlist $main $main { param($doc, $m, $item) Set-Disabled $m $item $noShow } | Out-Null

$src = Copy-Examples "$Round\missing"
$missing = Edit-Playlist $src ($src -replace 'All features example', 'Missing files') {
    param($doc, $m, $item)
    Set-Disabled $m $item $noShow
    (& $item 'Love letters').SelectSingleNode('n:FileToPlay', $m).InnerText = '../Source files/Missing love letters.mp3'
    $laugh = & $item 'Laughter'
    $laugh.SelectSingleNode('n:FileToPlay', $m).InnerText = '../Source files/Missing laughter.wav'
    $f = (& $item 'Chime').CloneNode($true)
    $f.SelectSingleNode('n:Name', $m).InnerText = 'Laughter follower'
    $f.SelectSingleNode('n:DelayType', $m).InnerText = 'TimedFromStart'
    $f.SelectSingleNode('n:DelayBefore', $m).InnerText = '300'
    $laugh.ParentNode.InsertAfter($f, $laugh) | Out-Null
}

$src = Copy-Examples "$Round\variants"
$variants = Edit-Playlist $src ($src -replace 'All features example', 'Variants') {
    param($doc, $m, $item)
    Set-Disabled $m $item (@('Love letters', 'Fade effect', 'Pan effect') + $noShow)
    # "Big Ben chime" is disabled in the committed example: the clone is enabled
    $c = (& $item 'Big Ben chime, 5 sec after start').CloneNode($true)
    $c.SelectSingleNode('n:Name', $m).InnerText = 'Flute companion'
    $c.SelectSingleNode('n:IsEnabled', $m).InnerText = 'true'
    $c.SelectSingleNode('n:DelayReference', $m).InnerText = 'LastProducer'
    $c.SelectSingleNode('n:DelayBefore', $m).InnerText = '500'
    $flute = & $item 'Flute music'
    $flute.ParentNode.InsertAfter($c, $flute) | Out-Null
}

foreach ($p in $main, $missing, $variants) {
    [xml]$x = Get-Content $p -Raw
    "$p"
    $x.PlayerActionCollection.Items.ChildNodes | ForEach-Object {
        "  $(if ($_.IsEnabled -eq 'false') { 'off' } else { '   ' }) $($_.Name) | $($_.ExecutionType) $($_.DelayType) $($_.DelayReference) $($_.DelayBefore) | $($_.FileToPlay)"
    }
}
