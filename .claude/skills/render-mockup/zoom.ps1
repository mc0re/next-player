<#
.SYNOPSIS
    Enlarges strips of a sheet rendered at real size pixel by pixel (nearest neighbour), to judge small images as
    the screen shows them.

.DESCRIPTION
    Each strip is "label=x,y,w,h" in pixels of the input PNG. Strips are laid out -PerRow to a row (for example one
    per skin), each enlarged -Factor times; the label of a row's first strip is written at the row's left.
    No dependencies but System.Drawing; PowerShell 7 or Windows PowerShell.

    & .\zoom.ps1 -In <sheet.png> -Out <zoom.png> -Strips 'L1 Lane=194,143,150,42','=560,143,150,42'
        [-PerRow 3] [-Factor 4] [-Title <text>]
    Call it in process (&, from a script that builds the strip list): through pwsh -File the strings are split at
    their spaces and the call fails.
#>
param(
    [Parameter(Mandatory)][string]$In,
    [Parameter(Mandatory)][string]$Out,
    [Parameter(Mandatory)][string[]]$Strips,
    [int]$PerRow = 1,
    [int]$Factor = 4,
    [string]$Title
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$Strips = @($Strips | ForEach-Object { $_ -split ',(?=[^,]*=)' })   # one string 'a=..,b=..' is split at the labels
$items = foreach ($s in $Strips) {
    $name, $rect = $s -split '=', 2
    $n = @($rect -split ',' | ForEach-Object { [int]$_ })
    if ($n.Count -ne 4) { throw "Strip '$s': expected label=x,y,w,h." }
    [pscustomobject]@{ Label = $name; Rect = New-Object System.Drawing.Rectangle $n[0], $n[1], $n[2], $n[3] }
}
if (-not $Title) { $Title = "Real size, each pixel enlarged $Factor times" }

$cw = [int]($items | ForEach-Object { $_.Rect.Width } | Measure-Object -Maximum).Maximum
$ch = [int]($items | ForEach-Object { $_.Rect.Height } | Measure-Object -Maximum).Maximum
$label = 130
$rows = [int][Math]::Ceiling($items.Count / [double]$PerRow)
[int]$W = $label + $PerRow * ($cw * $Factor + 10); [int]$H = 30 + $rows * ($ch * $Factor + 8)

$src = [System.Drawing.Bitmap]::FromFile((Resolve-Path $In).Path)
$dst = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($dst)
$g.Clear([System.Drawing.Color]::FromArgb(237, 235, 231))
$g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
$font = New-Object System.Drawing.Font 'Segoe UI', 10, ([System.Drawing.FontStyle]::Bold)
$g.DrawString($Title, $font, [System.Drawing.Brushes]::Black, 6, 6)

for ($i = 0; $i -lt $items.Count; $i++) {
    [int]$r = [Math]::Floor($i / $PerRow); [int]$c = $i % $PerRow
    [int]$dy = 30 + $r * ($ch * $Factor + 8)
    if ($c -eq 0) { $g.DrawString($items[$i].Label, $font, [System.Drawing.Brushes]::Black, 6, $dy + [int]($ch * $Factor / 2) - 24) }
    $s = $items[$i].Rect
    $dstRect = New-Object System.Drawing.Rectangle ($label + $c * ($cw * $Factor + 10)), $dy, ($s.Width * $Factor), ($s.Height * $Factor)
    $g.DrawImage($src, $dstRect, $s, [System.Drawing.GraphicsUnit]::Pixel)
}

$g.Dispose(); $dst.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png); $dst.Dispose(); $src.Dispose()
"$Out  $W x $H"
