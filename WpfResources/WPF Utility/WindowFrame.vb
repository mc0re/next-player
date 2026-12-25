Imports System.Runtime.InteropServices
Imports System.Windows.Interop
Imports System.Windows.Shell
Imports System.Windows.Threading


''' <summary>
''' Behaviour of the windows drawn with the skin's own frame (<c>SkinWindowStyle</c>): the window chrome and the
''' caption commands, no window on screen before its first frame, and a maximized window kept inside the work area of
''' its monitor.
''' </summary>
''' <remarks>
''' <see cref="IsEnabledProperty"/> is set once, before the window is shown (the style does it); it cannot be switched
''' off again.
''' </remarks>
Public NotInheritable Class WindowFrame

#Region " Constants "

    ''' <summary>
    ''' Height of the caption bar of <c>SkinWindowTemplate</c> in DIP, its 1 DIP outline included.
    ''' </summary>
    Public Const CaptionHeight As Double = 30


    ''' <summary>
    ''' Width of the resize border along the inside of the window edge in DIP; the template keeps the content off it.
    ''' </summary>
    Public Const ResizeBorderWidth As Double = 5


    ''' <summary>
    ''' Longest time a window stays cloaked while no frame is rendered (a window shown minimized).
    ''' </summary>
    Private Shared ReadOnly MaxCloakTime As TimeSpan = TimeSpan.FromSeconds(2)


    Private Const DwmwaCloak As Integer = 13


    Private Const MonitorDefaultToNearest As Integer = 2

#End Region


#Region " IsEnabled dependency property "

    Public Shared ReadOnly IsEnabledProperty As DependencyProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", GetType(Boolean), GetType(WindowFrame),
        New FrameworkPropertyMetadata(False, AddressOf IsEnabledChanged))


    Private Shared Sub IsEnabledChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
        Dim wnd = TryCast(d, Window)
        If wnd Is Nothing OrElse Not CBool(e.NewValue) Then Return

        Attach(wnd)
    End Sub


    Public Shared Function GetIsEnabled(wnd As Window) As Boolean
        Return CBool(wnd.GetValue(IsEnabledProperty))
    End Function


    Public Shared Sub SetIsEnabled(wnd As Window, value As Boolean)
        wnd.SetValue(IsEnabledProperty, value)
    End Sub

#End Region


#Region " MaximizedPadding read-only dependency property "

    Private Shared ReadOnly MaximizedPaddingPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "MaximizedPadding", GetType(Thickness), GetType(WindowFrame),
        New FrameworkPropertyMetadata(New Thickness()))


    Public Shared ReadOnly MaximizedPaddingProperty As DependencyProperty = MaximizedPaddingPropertyKey.DependencyProperty


    ''' <summary>
    ''' The part of a maximized window outside the work area of its monitor in DIP, zero in the other states; the
    ''' template pads its content by it.
    ''' </summary>
    Public Shared Function GetMaximizedPadding(wnd As Window) As Thickness
        Return CType(wnd.GetValue(MaximizedPaddingProperty), Thickness)
    End Function

#End Region


#Region " CloakTimer dependency property "

    ''' <summary>
    ''' Runs while the window is cloaked; Nothing before and after.
    ''' </summary>
    Private Shared ReadOnly CloakTimerProperty As DependencyProperty = DependencyProperty.RegisterAttached(
        "CloakTimer", GetType(DispatcherTimer), GetType(WindowFrame))

#End Region


#Region " Init and clean-up "

    Private Sub New()
    End Sub


    ''' <summary>
    ''' Give the window its chrome and the caption commands, and follow its state and placement.
    ''' </summary>
    Private Shared Sub Attach(wnd As Window)
        If WindowChrome.GetWindowChrome(wnd) IsNot Nothing Then Return

        WindowChrome.SetWindowChrome(wnd, New WindowChrome() With {
            .GlassFrameThickness = New Thickness(0),
            .CornerRadius = New CornerRadius(0),
            .UseAeroCaptionButtons = False
        })
        UpdateChrome(wnd)

        wnd.CommandBindings.Add(New CommandBinding(SystemCommands.MinimizeWindowCommand, AddressOf MinimizeWindowCommandExecuted))
        wnd.CommandBindings.Add(New CommandBinding(SystemCommands.MaximizeWindowCommand, AddressOf MaximizeWindowCommandExecuted))
        wnd.CommandBindings.Add(New CommandBinding(SystemCommands.RestoreWindowCommand, AddressOf RestoreWindowCommandExecuted))
        wnd.CommandBindings.Add(New CommandBinding(SystemCommands.CloseWindowCommand, AddressOf CloseWindowCommandExecuted))
        wnd.CommandBindings.Add(New CommandBinding(SystemCommands.ShowSystemMenuCommand, AddressOf ShowSystemMenuCommandExecuted))

        AddHandler wnd.SourceInitialized, AddressOf SourceInitializedHandler
        AddHandler wnd.ContentRendered, AddressOf ContentRenderedHandler
        AddHandler wnd.StateChanged, AddressOf PlacementChangedHandler
        AddHandler wnd.LocationChanged, AddressOf PlacementChangedHandler
        AddHandler wnd.SizeChanged, AddressOf PlacementChangedHandler
    End Sub

#End Region


#Region " Command handlers "

    Private Shared Sub MinimizeWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        SystemCommands.MinimizeWindow(DirectCast(sender, Window))
        e.Handled = True
    End Sub


    Private Shared Sub MaximizeWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        SystemCommands.MaximizeWindow(DirectCast(sender, Window))
        e.Handled = True
    End Sub


    Private Shared Sub RestoreWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        SystemCommands.RestoreWindow(DirectCast(sender, Window))
        e.Handled = True
    End Sub


    Private Shared Sub CloseWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        SystemCommands.CloseWindow(DirectCast(sender, Window))
        e.Handled = True
    End Sub


    ''' <summary>
    ''' Open the system menu below the element that asked for it (the icon), else below the caption's left end.
    ''' </summary>
    Private Shared Sub ShowSystemMenuCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        Dim wnd = DirectCast(sender, Window)
        Dim source = PresentationSource.FromVisual(wnd)
        If source?.CompositionTarget Is Nothing Then Return

        Dim element = If(TryCast(e.OriginalSource, FrameworkElement), wnd)
        Dim below = If(element Is wnd, New Point(0, CaptionHeight), New Point(0, element.ActualHeight))
        Dim screenPoint = source.CompositionTarget.TransformFromDevice.Transform(element.PointToScreen(below))

        SystemCommands.ShowSystemMenu(wnd, screenPoint)
        e.Handled = True
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' Cloak the window until its first frame is rendered: until then the screen would show an empty, white window.
    ''' </summary>
    Private Shared Sub SourceInitializedHandler(sender As Object, e As EventArgs)
        Dim wnd = DirectCast(sender, Window)
        UpdateChrome(wnd)

        If Not SetCloaked(New WindowInteropHelper(wnd).Handle, True) Then Return

        ' The constructor starts the timer.
        Dim timer As New DispatcherTimer(MaxCloakTime, DispatcherPriority.Background, Sub() Uncloak(wnd), wnd.Dispatcher)
        wnd.SetValue(CloakTimerProperty, timer)
    End Sub


    Private Shared Sub ContentRenderedHandler(sender As Object, e As EventArgs)
        Uncloak(DirectCast(sender, Window))
    End Sub


    Private Shared Sub PlacementChangedHandler(sender As Object, e As EventArgs)
        UpdateChrome(DirectCast(sender, Window))
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Set the padding of a maximized window, and the caption and resize areas of the chrome for the window's state:
    ''' no resize border while maximized or when the window cannot be resized.
    ''' </summary>
    Private Shared Sub UpdateChrome(wnd As Window)
        Dim chrome = WindowChrome.GetWindowChrome(wnd)
        If chrome Is Nothing Then Return

        Dim isMaximized = wnd.WindowState = WindowState.Maximized
        Dim padding = If(isMaximized, GetMaximizedOverhang(wnd), New Thickness())
        Dim canResize = Not isMaximized AndAlso
            (wnd.ResizeMode = ResizeMode.CanResize OrElse wnd.ResizeMode = ResizeMode.CanResizeWithGrip)
        Dim resizeBorder = New Thickness(If(canResize, ResizeBorderWidth, 0))

        ' The chrome counts its caption area from the window's top edge below the resize border.
        Dim chromeCaption = padding.Top + CaptionHeight - resizeBorder.Top

        wnd.SetValue(MaximizedPaddingPropertyKey, padding)

        If chrome.ResizeBorderThickness <> resizeBorder Then
            chrome.ResizeBorderThickness = resizeBorder
        End If

        If chrome.CaptionHeight <> chromeCaption Then
            chrome.CaptionHeight = chromeCaption
        End If
    End Sub


    ''' <summary>
    ''' How far a maximized window reaches beyond the work area of its monitor, in DIP: Windows places it so that the
    ''' frame it would draw lies outside, and the chrome turns that frame into client area.
    ''' </summary>
    Private Shared Function GetMaximizedOverhang(wnd As Window) As Thickness
        Dim hwnd = New WindowInteropHelper(wnd).Handle
        Dim source = PresentationSource.FromVisual(wnd)
        If hwnd = IntPtr.Zero OrElse source?.CompositionTarget Is Nothing Then Return New Thickness()

        Dim windowRect As NativeRect
        Dim info As New NativeMonitorInfo With {.Size = Marshal.SizeOf(GetType(NativeMonitorInfo))}
        If Not GetWindowRect(hwnd, windowRect) Then Return New Thickness()
        If Not GetMonitorInfo(MonitorFromWindow(hwnd, MonitorDefaultToNearest), info) Then Return New Thickness()

        Dim work = info.Work
        Dim toDip = source.CompositionTarget.TransformFromDevice

        Return New Thickness(
            Math.Max(0, work.Left - windowRect.Left) * toDip.M11,
            Math.Max(0, work.Top - windowRect.Top) * toDip.M22,
            Math.Max(0, windowRect.Right - work.Right) * toDip.M11,
            Math.Max(0, windowRect.Bottom - work.Bottom) * toDip.M22)
    End Function


    ''' <summary>
    ''' Show a window cloaked by <see cref="SourceInitializedHandler"/>; does nothing the second time.
    ''' </summary>
    Private Shared Sub Uncloak(wnd As Window)
        Dim timer = TryCast(wnd.GetValue(CloakTimerProperty), DispatcherTimer)
        If timer Is Nothing Then Return

        timer.Stop()
        wnd.ClearValue(CloakTimerProperty)

        ' Waits for the next composition, so that the render thread has presented the first frame.
        DwmFlush()
        SetCloaked(New WindowInteropHelper(wnd).Handle, False)
    End Sub


    Private Shared Function SetCloaked(hwnd As IntPtr, isCloaked As Boolean) As Boolean
        If hwnd = IntPtr.Zero Then Return False

        Dim value = If(isCloaked, 1, 0)

        Return DwmSetWindowAttribute(hwnd, DwmwaCloak, value, Marshal.SizeOf(value)) = 0
    End Function

#End Region


#Region " Native methods "

    <StructLayout(LayoutKind.Sequential)>
    Private Structure NativeRect
        Public Left As Integer
        Public Top As Integer
        Public Right As Integer
        Public Bottom As Integer
    End Structure


    <StructLayout(LayoutKind.Sequential)>
    Private Structure NativeMonitorInfo
        Public Size As Integer
        Public Monitor As NativeRect
        Public Work As NativeRect
        Public Flags As Integer
    End Structure


    ''' <summary>
    ''' Returns 0 (S_OK) on success.
    ''' </summary>
    <DllImport("dwmapi.dll")>
    Private Shared Function DwmSetWindowAttribute(hwnd As IntPtr, attribute As Integer, ByRef value As Integer, size As Integer) As Integer
    End Function


    <DllImport("dwmapi.dll")>
    Private Shared Function DwmFlush() As Integer
    End Function


    <DllImport("user32.dll")>
    Private Shared Function GetWindowRect(hwnd As IntPtr, <Out> ByRef rect As NativeRect) As <MarshalAs(UnmanagedType.Bool)> Boolean
    End Function


    <DllImport("user32.dll")>
    Private Shared Function MonitorFromWindow(hwnd As IntPtr, flags As Integer) As IntPtr
    End Function


    <DllImport("user32.dll")>
    Private Shared Function GetMonitorInfo(monitor As IntPtr, ByRef info As NativeMonitorInfo) As <MarshalAs(UnmanagedType.Bool)> Boolean
    End Function

#End Region

End Class
