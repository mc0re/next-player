# Win32 message boxes of the player (dot-source after live-lib.ps1): find them, read the buttons and the default,
# answer by Enter or by a button. Works on a locked desktop. The box's title is "NexT Player", the same as the end of
# the main window's title: `player.ps1 shot -Window 'NexT Player'` fails while a box is open (two windows match).
Add-Type -Namespace LiveBox -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern IntPtr GetDlgItem(IntPtr h, int id);
[DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
[DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
'@ -ErrorAction SilentlyContinue


function Get-MessageBox {
    # Open message boxes (#32770) of the player, as UI Automation elements.
    @(Get-PlayerWindowElements | Where-Object { $_.Current.ClassName -eq '#32770' })
}


function Get-BoxInfo($Box) {
    # Text, buttons (id 1 OK, 2 Cancel, 6 Yes, 7 No) and which one is the default.
    $h = [IntPtr]$Box.Current.NativeWindowHandle
    $def = [LiveBox.Native]::SendMessage($h, 0x0400, [IntPtr]::Zero, [IntPtr]::Zero).ToInt64() -band 0xFFFF   # DM_GETDEFID
    $buttons = foreach ($id in 1, 2, 6, 7) {
        $b = [LiveBox.Native]::GetDlgItem($h, $id)
        if ($b -eq [IntPtr]::Zero) { continue }
        $sb = New-Object System.Text.StringBuilder 64
        [LiveBox.Native]::GetWindowText($b, $sb, 64) | Out-Null
        $style = [LiveBox.Native]::GetWindowLong($b, -16)
        "$id '$sb'$(if (($style -band 0xF) -eq 1) { ' default-style' })"
    }
    $text = @($Box.FindAll($script:Scope::Descendants, $script:TextCond) | ForEach-Object { $_.Current.Name }) -join ' | '
    "title='$($Box.Current.Name)' text='$text' buttons=[$($buttons -join ', ')] DM_GETDEFID=$def"
}


function Send-BoxEnter($Box) {
    # Enter posted to the box answers with its default button.
    $h = [IntPtr]$Box.Current.NativeWindowHandle
    [LiveBox.Native]::PostMessage($h, 0x0100, [IntPtr]0x0D, [IntPtr]1) | Out-Null
    [LiveBox.Native]::PostMessage($h, 0x0101, [IntPtr]0x0D, [IntPtr]([long]0xC0000001)) | Out-Null
}


function Press-BoxButton($Box, [int]$Id) {
    $b = [LiveBox.Native]::GetDlgItem([IntPtr]$Box.Current.NativeWindowHandle, $Id)
    if ($b -eq [IntPtr]::Zero) { throw "The box has no button $Id." }
    [LiveBox.Native]::SendMessage($b, 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null   # BM_CLICK
}
