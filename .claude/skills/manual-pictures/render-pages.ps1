# Renders the manual as the About window reads it (WPF FlowDocument) to page PNGs, to look at text and pictures.
# Run with Windows PowerShell 5.1 in STA:
#   powershell.exe -NoProfile -STA -File render-pages.ps1 -Out <dir> [-Rtf <file.rtf>] [-First 1] [-Last 999]
# Pages are 816 x 1056 px (Letter at 96 DPI, 60 px padding): page<NNN>.png. The numbers are not Word's pages; find
# a passage by looking at the pages near its share of the text. Fonts and sizes are what WPF shows, not Word.
param(
    [string]$Rtf,
    [Parameter(Mandatory)] [string]$Out,
    [int]$First = 1,
    [int]$Last = 9999
)

# Windows PowerShell 5.1 has no $PSScriptRoot in parameter defaults
if (-not $Rtf) { $Rtf = Join-Path $PSScriptRoot '..\..\..\NextPlayer\Resources\LocalHelp.rtf' }
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
New-Item -ItemType Directory -Force $Out | Out-Null

$doc = New-Object System.Windows.Documents.FlowDocument
$tr = New-Object System.Windows.Documents.TextRange($doc.ContentStart, $doc.ContentEnd)
$fs = [IO.File]::OpenRead((Resolve-Path $Rtf))
try { $tr.Load($fs, [System.Windows.DataFormats]::Rtf) } finally { $fs.Close() }

$doc.PageWidth = 816; $doc.PageHeight = 1056; $doc.ColumnWidth = 816
$doc.PagePadding = New-Object System.Windows.Thickness(60)
$doc.Background = [System.Windows.Media.Brushes]::White
$pag = ([System.Windows.Documents.IDocumentPaginatorSource]$doc).DocumentPaginator
$pag.ComputePageCount()
$n = $pag.PageCount

for ($i = $First - 1; $i -lt [math]::Min($n, $Last); $i++) {
    $page = $pag.GetPage($i)
    $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap(816, 1056, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $dv = New-Object System.Windows.Media.DrawingVisual
    $dc = $dv.RenderOpen()
    $dc.DrawRectangle([System.Windows.Media.Brushes]::White, $null, (New-Object System.Windows.Rect(0, 0, 816, 1056)))
    $dc.Close()
    $bmp.Render($dv); $bmp.Render($page.Visual)
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $f = [IO.File]::Create((Join-Path $Out ('page{0:000}.png' -f ($i + 1))))
    try { $enc.Save($f) } finally { $f.Close() }
}

"pages: $n"
