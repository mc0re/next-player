# Loads an RTF file the way the About window does (WPF FlowDocument) and writes its plain text.
# Run with Windows PowerShell 5.1 in STA: powershell.exe -STA -File rtf-text.ps1 -Path <file.rtf> -Out <file.txt>
param(
    [Parameter(Mandatory)] [string]$Path,
    [Parameter(Mandatory)] [string]$Out,
    # Print the structure (paragraph or list item) of every block whose text matches this pattern.
    [string]$Show
)

Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase

$doc = New-Object System.Windows.Documents.FlowDocument
$range = New-Object System.Windows.Documents.TextRange($doc.ContentStart, $doc.ContentEnd)
$fs = [System.IO.File]::OpenRead($Path)
try { $range.Load($fs, [System.Windows.DataFormats]::Rtf) } finally { $fs.Close() }

$range = New-Object System.Windows.Documents.TextRange($doc.ContentStart, $doc.ContentEnd)
[System.IO.File]::WriteAllText($Out, $range.Text)
"Blocks: $($doc.Blocks.Count); chars: $($range.Text.Length)"

function Show-Blocks($blocks, $depth) {
    foreach ($b in $blocks) {
        $t = (New-Object System.Windows.Documents.TextRange($b.ContentStart, $b.ContentEnd)).Text

        if ($b -is [System.Windows.Documents.Paragraph] -and $t -match $Show) {
            '{0}Paragraph parent={1} margin={2} indent={3} | {4}' -f (' ' * $depth), $b.Parent.GetType().Name,
                $b.Margin, $b.TextIndent, ($t.Substring(0, [Math]::Min(60, $t.Length)) -replace "`t", '\t')
        }

        if ($b -is [System.Windows.Documents.List]) { foreach ($li in $b.ListItems) { Show-Blocks $li.Blocks ($depth + 2) } }
        elseif ($b -is [System.Windows.Documents.Section]) { Show-Blocks $b.Blocks ($depth + 2) }
    }
}

if ($Show) { Show-Blocks $doc.Blocks 0 }
