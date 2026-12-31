# Load the player's own application resources off-screen: the compiled dictionaries (BAML) of Application.xaml and
# the real SkinColorBinding, so brushes change in place when a skin is loaded, as in the player.
# Windows PowerShell 5.1, -STA. Dot-source after setting $Bin (a COPY of NextPlayer\bin\Debug: loaded DLLs stay
# locked until the process ends). Optional before dot-sourcing: $PreLoad, a script block run after the configuration
# fake is registered and before the dictionaries are parsed (register further InterfaceMapper fakes there: markup
# extensions such as VoiceConfigBinding capture their source while the dictionary is parsed).
# Defines $np (NextPlayer assembly), $app, $skin and the functions Load-Skin, New-Toggle, Render, Save-Png, Get-Tag.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml
$Repo = Resolve-Path "$PSScriptRoot\..\..\.."

[AppDomain]::CurrentDomain.add_AssemblyResolve({
    param($s, $e)
    $n = (New-Object Reflection.AssemblyName $e.Name).Name
    foreach ($ext in '.dll', '.exe') {
        $f = Join-Path $Bin "$n$ext"
        if (Test-Path $f) { return [Reflection.Assembly]::LoadFrom($f) }
    }
    $null
})

foreach ($a in 'Common', 'WpfResources', 'WpfTemplates', 'PlayerActions', 'AudioChannelLibrary', 'AudioPlayerLibrary', 'VoiceControlLibrary') {
    [Reflection.Assembly]::LoadFrom("$Bin\$a.dll") | Out-Null
}
$np = [Reflection.Assembly]::LoadFrom("$Bin\NextPlayer.exe")

Add-Type -ReferencedAssemblies "$Bin\Common.dll", 'System.dll' -TypeDefinition @'
public class FakeConfig : Common.IConfiguration {
    private Common.ISkinConfiguration mSkin;
    public FakeConfig(Common.ISkinConfiguration skin) { mSkin = skin; }
    public Common.ISkinConfiguration Skin { get { return mSkin; } }
    public Common.IPlaylist CurrentActionCollection { get; set; }
    public string CurrentSkinPath { get; set; }
    public System.ComponentModel.INotifyPropertyChanged CurrentEnvironment { get; set; }
    public void SetEnvironments(System.Collections.Generic.IEnumerable<Common.IPlaylistConfigurationItem> l, string name) { }
    public string EnvironmentName { get; set; }
    public float VolumePrecision { get; set; }
    public float BalancePrecision { get; set; }
    public System.TimeSpan DefaultDuration { get; set; }
    public int VolumeBlendMilliseconds { get { return 30; } }
    public int StopFadeMilliseconds { get { return 20; } }
    public int EffectStepMilliseconds { get { return 100; } }
}
'@

function Load-Skin([string]$Tps) {
    $fs = [IO.File]::OpenRead($Tps)
    try { $skin.Load($fs) } finally { $fs.Close() }
}


function Register-Fake([type]$Interface, $Instance) {
    [Common.InterfaceMapper].GetMethod('SetInstance').MakeGenericMethod($Interface).Invoke($null, [object[]]@($Instance.PSObject.BaseObject)) | Out-Null
}

# The skin's colours are bound before any brush is resolved
$skin = New-Object WpfResources.SkinConfiguration
$cfg = New-Object FakeConfig $skin
Register-Fake ([Common.IConfiguration]) $cfg

if ($PreLoad) { & $PreLoad }

# A plain Application: creating NextPlayer.Application runs its error handler (start-up box, exit)
[Windows.Application]::ResourceAssembly = $np
$app = New-Object Windows.Application
$appXaml = [xml](Get-Content "$Repo\NextPlayer\Application.xaml" -Raw)
$sources = $appXaml.Application.'Application.Resources'.ResourceDictionary.'ResourceDictionary.MergedDictionaries'.ResourceDictionary | ForEach-Object { $_.Source }
foreach ($s in $sources) {
    $uri = if ($s.StartsWith('/')) { "pack://application:,,,$s" } else { "pack://application:,,,/NextPlayer;component/$s" }
    try {
        $rd = New-Object Windows.ResourceDictionary
        $rd.set_Source((New-Object Uri $uri))   # $rd.Source = ... would add a dictionary entry
        $app.Resources.MergedDictionaries.Add($rd)
    } catch {
        Write-Host "skip $s : $($_.Exception.InnerException.Message)"
    }
}


function New-Toggle([string]$Type, [string]$Style, [string]$ContentKey, [string]$Text) {
    $c = New-Object $Type
    $c.SetResourceReference([Windows.FrameworkElement]::StyleProperty, $Style)
    if ($ContentKey) { $c.SetResourceReference([Windows.Controls.ContentControl]::ContentProperty, $ContentKey) }
    if ($Text) { $c.Content = $Text }
    $c
}


function Render($Element, [int]$W, [int]$H, [double]$Dpi = 120) {
    $Element.Measure((New-Object Windows.Size $W, $H))
    $Element.Arrange((New-Object Windows.Rect 0, 0, $W, $H))
    $Element.UpdateLayout()
    $Element.Dispatcher.Invoke([Action] {}, 'Background')
    $Element.UpdateLayout()
    $px = [int][Math]::Ceiling($W * $Dpi / 96); $py = [int][Math]::Ceiling($H * $Dpi / 96)
    $bmp = New-Object Windows.Media.Imaging.RenderTargetBitmap $px, $py, $Dpi, $Dpi, ([Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($Element)
    $bmp
}


function Save-Png($Bmp, [string]$File) {
    $enc = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($Bmp))
    $fs = [IO.File]::Create($File); try { $enc.Save($fs) } finally { $fs.Close() }
}


function Get-Tag($Ctl) {
    $part = $Ctl.Template.FindName('InvertedContent', $Ctl)
    if ($part) { [string]$part.Tag + '/' + $part.Visibility } else { '-' }
}
