# Pixel comparison of the cell PNGs of two measure-toggles.ps1 runs: per cell the number of differing pixels.
# -Flat compares the PNGs of the two folders themselves (any before/after pair of render folders), not their cells\.
# powershell.exe -NoProfile -STA -File compare-cells.ps1 -A <dir> -B <dir> [-Flat]
param([string]$A, [string]$B, [switch]$Flat)
if (-not $Flat) { $A = Join-Path $A 'cells'; $B = Join-Path $B 'cells' }

Add-Type -AssemblyName PresentationCore, WindowsBase


function Read-Pixels([string]$File) {
    $img = New-Object Windows.Media.Imaging.BitmapImage
    $img.BeginInit(); $img.UriSource = [Uri]$File; $img.CacheOption = 'OnLoad'; $img.EndInit()
    $c = New-Object Windows.Media.Imaging.FormatConvertedBitmap $img, ([Windows.Media.PixelFormats]::Bgra32), $null, 0
    $buf = New-Object byte[] ($c.PixelWidth * $c.PixelHeight * 4)
    $c.CopyPixels($buf, $c.PixelWidth * 4, 0)
    , $buf
}


foreach ($f in Get-ChildItem "$A\*.png" | Sort-Object Name) {
    $other = Join-Path $B $f.Name
    if (-not (Test-Path $other)) { '{0,-32} missing in B' -f $f.Name; continue }
    $p = Read-Pixels $f.FullName; $q = Read-Pixels $other
    if ($p.Length -ne $q.Length) { '{0,-32} size differs' -f $f.Name; continue }
    $n = 0
    for ($i = 0; $i -lt $p.Length; $i += 4) {
        if ($p[$i] -ne $q[$i] -or $p[$i + 1] -ne $q[$i + 1] -or $p[$i + 2] -ne $q[$i + 2]) { $n++ }
    }
    '{0,-32} {1}' -f $f.Name, $(if ($n -eq 0) { 'identical' } else { "$n px differ" })
}
