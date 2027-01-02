# The checks after a picture pass: text unchanged except the intended sentences, CR = LF, the picture counts, and
# which pictures changed, came or went.
#   pwsh -NoProfile -File check-pictures.ps1 -Before <before.rtf> -Work <dir> [-After <file.rtf>]
# <before.rtf> is a copy of the working file taken before the pass (not `git show HEAD:`, which gives LF line ends).
# Writes before.txt / after.txt into <Work> and prints the text lines that differ.
param(
    [Parameter(Mandatory)] [string]$Before,
    [Parameter(Mandatory)] [string]$Work,
    [string]$After = (Join-Path $PSScriptRoot '..\..\..\NextPlayer\Resources\LocalHelp.rtf')
)

$ErrorActionPreference = 'Stop'
$After = (Resolve-Path $After).Path
$rtfText = Join-Path $PSScriptRoot '..\rtf-check\rtf-text.ps1'
New-Item -ItemType Directory -Force $Work | Out-Null

foreach ($pair in @(@($Before, 'before.txt'), @($After, 'after.txt'))) {
    $txt = Join-Path $Work $pair[1]
    if ($pair[1] -eq 'after.txt' -or -not (Test-Path $txt)) {
        powershell.exe -NoProfile -STA -File $rtfText -Path $pair[0] -Out $txt | Out-Null
    }
}

'--- text lines that differ (=> after, <= before)'
Compare-Object (Get-Content (Join-Path $Work 'before.txt')) (Get-Content (Join-Path $Work 'after.txt')) |
    ForEach-Object { $_.SideIndicator + ' ' + $_.InputObject.Substring(0, [math]::Min(160, $_.InputObject.Length)) }

'--- pictures shown by WPF'
'before: ' + (powershell.exe -NoProfile -STA -File (Join-Path $PSScriptRoot 'wpf-images.ps1') -Path $Before)
'after:  ' + (powershell.exe -NoProfile -STA -File (Join-Path $PSScriptRoot 'wpf-images.ps1') -Path $After)

'--- numbered pictures'
python (Join-Path $PSScriptRoot 'compare_pictures.py') $Before $After
