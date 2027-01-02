# Counts the pictures the WPF reader shows (the About window): fewer than the numbered pictures, because the WMF
# result of a floating picture and some old shapes are not shown.
# Run with Windows PowerShell 5.1 in STA: powershell.exe -NoProfile -STA -File wpf-images.ps1 [-Path <file.rtf>]
param([string]$Path)

# Windows PowerShell 5.1 has no $PSScriptRoot in parameter defaults
if (-not $Path) { $Path = Join-Path $PSScriptRoot '..\..\..\NextPlayer\Resources\LocalHelp.rtf' }
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase

$doc = New-Object System.Windows.Documents.FlowDocument
$tr = New-Object System.Windows.Documents.TextRange($doc.ContentStart, $doc.ContentEnd)
$fs = [IO.File]::OpenRead((Resolve-Path $Path))
try { $tr.Load($fs, [System.Windows.DataFormats]::Rtf) } finally { $fs.Close() }

$n = 0
$walker = $doc.ContentStart
while ($walker -ne $null) {
    if ($walker.GetPointerContext([System.Windows.Documents.LogicalDirection]::Forward) -eq 'EmbeddedElement') {
        if ($walker.GetAdjacentElement('Forward') -is [System.Windows.Controls.Image]) { $n++ }
    }
    $walker = $walker.GetNextContextPosition('Forward')
}

"WPF images: $n"
