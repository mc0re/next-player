Imports System.ComponentModel
Imports System.Windows.Controls.Primitives
Imports System.Windows.Media


''' <summary>
''' A button whose click opens a flyout, the pop-up of its template, or closes it.
''' </summary>
''' <remarks>
''' Opened with the pointer or by UI Automation, the flyout never takes the keyboard: the focus goes back where it was,
''' a key closes the flyout and then does what it always does, Esc only closes it. Opened with Enter or Space on the
''' button, or by <see cref="OpenFlyout"/> for the keyboard, the derived class works the flyout with the keys. The
''' flyout also closes after a press on one of its parts (unless <see cref="ClosesAfterClick"/> says otherwise), with a
''' press anywhere else in the window, and when the window is deactivated, moved or resized. The pop-up never takes the
''' mouse capture, so the press that closes it still reaches its target.
''' </remarks>
<TemplatePart(Name:="PART_Popup", Type:=GetType(Popup))>
<TemplatePart(Name:="PART_FlyoutBorder", Type:=GetType(FrameworkElement))>
Public MustInherit Class FlyoutButton
    Inherits Button

#Region " Constants "

    ''' <summary>
    ''' The gap between the flyout and the button.
    ''' </summary>
    Protected Const FlyoutGap = 2.0

#End Region


#Region " Fields "

    ''' <summary>
    ''' The frame of the flyout: its size places the pop-up.
    ''' </summary>
    Private mFlyoutBorder As FrameworkElement


    ''' <summary>
    ''' The window whose events close the flyout; Nothing while the button is not loaded.
    ''' </summary>
    Private mWindow As Window


    Private ReadOnly mWindowMouseDownHandler As New MouseButtonEventHandler(AddressOf WindowPreviewMouseDownHandler)


    Private ReadOnly mWindowKeyDownHandler As New KeyEventHandler(AddressOf WindowPreviewKeyDownHandler)


    ''' <summary>
    ''' The element that had the keyboard focus before a press on the button: it gets it back.
    ''' </summary>
    Private mFocusBeforePress As IInputElement


    ''' <summary>
    ''' Whether the click being handled comes from Enter or Space.
    ''' </summary>
    Private mIsKeyboardClick As Boolean

#End Region


#Region " FlyoutBoundary dependency property "

    Public Shared ReadOnly FlyoutBoundaryProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(FlyoutBoundary), GetType(FrameworkElement), GetType(FlyoutButton),
        New PropertyMetadata(Nothing))


    <Category("Layout"), Description("The element that places the flyout")>
    Public Property FlyoutBoundary As FrameworkElement
        Get
            Return CType(GetValue(FlyoutBoundaryProperty), FrameworkElement)
        End Get
        Set(value As FrameworkElement)
            SetValue(FlyoutBoundaryProperty, value)
        End Set
    End Property

#End Region


#Region " IsFlyoutOpen dependency property "

    Public Shared ReadOnly IsFlyoutOpenProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsFlyoutOpen), GetType(Boolean), GetType(FlyoutButton),
        New PropertyMetadata(False, New PropertyChangedCallback(AddressOf IsFlyoutOpenChanged)))


    <Category("Appearance"), Description("Whether the flyout is open")>
    Public Property IsFlyoutOpen As Boolean
        Get
            Return CBool(GetValue(IsFlyoutOpenProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsFlyoutOpenProperty, value)
        End Set
    End Property


    Private Shared Sub IsFlyoutOpenChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, FlyoutButton)

        If Not CBool(args.NewValue) Then
            this.IsKeyboardMode = False
        End If

        this.OnFlyoutOpenChanged(CBool(args.NewValue))
    End Sub

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether the open flyout was opened for the keyboard and takes its keys.
    ''' </summary>
    Protected Property IsKeyboardMode As Boolean


    ''' <summary>
    ''' The pop-up of the template; Nothing before the template is applied.
    ''' </summary>
    Protected ReadOnly Property FlyoutPopup As Popup

#End Region


#Region " Init and clean-up "

    Public Sub New()
        [AddHandler](ClickEvent, New RoutedEventHandler(AddressOf ItemClickHandler))
    End Sub


    Private Sub LoadedHandler() Handles Me.Loaded
        AttachWindow(Window.GetWindow(Me))
    End Sub


    Private Sub UnloadedHandler() Handles Me.Unloaded
        CloseFlyout()
        AttachWindow(Nothing)
    End Sub

#End Region


#Region " Overrides "

    Public Overrides Sub OnApplyTemplate()
        MyBase.OnApplyTemplate()

        _FlyoutPopup = TryCast(GetTemplateChild("PART_Popup"), Popup)
        mFlyoutBorder = TryCast(GetTemplateChild("PART_FlyoutBorder"), FrameworkElement)
        If FlyoutPopup Is Nothing Then Return

        FlyoutPopup.Placement = PlacementMode.Custom
        FlyoutPopup.CustomPopupPlacementCallback = AddressOf PlaceFlyout
    End Sub


    ''' <summary>
    ''' A click, Enter or Space opens the flyout or closes it.
    ''' </summary>
    Protected Overrides Sub OnClick()
        If IsFlyoutOpen Then
            CloseFlyout()
        Else
            OpenFlyout(mIsKeyboardClick)
        End If

        MyBase.OnClick()
    End Sub


    ''' <summary>
    ''' Remember where the focus was: a press on the button takes it, the flyout gives it back.
    ''' </summary>
    Protected Overrides Sub OnPreviewMouseLeftButtonDown(e As MouseButtonEventArgs)
        If Not IsInFlyout(e.OriginalSource) Then
            Dim focused = Keyboard.FocusedElement
            mFocusBeforePress = If(focused Is Me, Nothing, focused)
        End If

        MyBase.OnPreviewMouseLeftButtonDown(e)
    End Sub


    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        mIsKeyboardClick = IsClickKey(e.Key)
        MyBase.OnKeyDown(e)
        mIsKeyboardClick = False
    End Sub


    Protected Overrides Sub OnKeyUp(e As KeyEventArgs)
        mIsKeyboardClick = IsClickKey(e.Key)
        MyBase.OnKeyUp(e)
        mIsKeyboardClick = False
    End Sub


    ''' <summary>
    ''' Tab or a click elsewhere: a flyout worked by the keyboard from the button closes.
    ''' </summary>
    Protected Overrides Sub OnLostKeyboardFocus(e As KeyboardFocusChangedEventArgs)
        MyBase.OnLostKeyboardFocus(e)

        If IsKeyboardMode Then
            CloseFlyout()
        End If
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' A part of the flyout was pressed: the flyout closes once its command has run, unless the part keeps it open.
    ''' </summary>
    Private Sub ItemClickHandler(sender As Object, args As RoutedEventArgs)
        If args.OriginalSource Is Me OrElse Not ClosesAfterClick(args.OriginalSource) Then Return

        Dispatcher.BeginInvoke(New Action(AddressOf CloseFlyout))
    End Sub


    Private Sub IsVisibleChangedHandler(sender As Object, args As DependencyPropertyChangedEventArgs) Handles Me.IsVisibleChanged
        If Not IsVisible Then CloseFlyout()
    End Sub


    ''' <summary>
    ''' A press outside the button and its flyout closes the flyout; the press still goes on to its target.
    ''' </summary>
    Private Sub WindowPreviewMouseDownHandler(sender As Object, args As MouseButtonEventArgs)
        If Not IsFlyoutOpen OrElse args.OriginalSource Is Me OrElse IsAncestorOfSource(args.OriginalSource) Then Return

        CloseFlyout()
    End Sub


    ''' <summary>
    ''' A flyout opened for the keyboard: the derived class's keys. Opened with the pointer: a key closes it and goes
    ''' on, Esc only closes it.
    ''' </summary>
    Private Sub WindowPreviewKeyDownHandler(sender As Object, args As KeyEventArgs)
        If Not IsFlyoutOpen Then Return

        If IsKeyboardMode Then
            OnFlyoutKeyDown(args)
            Return
        End If

        If IsModifierKey(args.Key) Then Return

        CloseFlyout()

        If args.Key = Key.Escape Then
            args.Handled = True
        End If
    End Sub


    ''' <summary>
    ''' The pop-up does not follow the window: close it when the window moves or goes to the background.
    ''' </summary>
    Private Sub WindowChangedHandler(sender As Object, args As EventArgs)
        CloseFlyout()
    End Sub


    Private Sub WindowSizeChangedHandler(sender As Object, args As SizeChangedEventArgs)
        CloseFlyout()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Open the flyout; for the keyboard, it takes the keys. Opened with the pointer, the focus goes back to where it
    ''' was before the press.
    ''' </summary>
    ''' <remarks>An open flyout switches to the keyboard when asked for it.</remarks>
    Public Sub OpenFlyout(byKeyboard As Boolean)
        IsKeyboardMode = byKeyboard
        CommandManager.InvalidateRequerySuggested()
        SetCurrentValue(IsFlyoutOpenProperty, True)

        If Not byKeyboard AndAlso mFocusBeforePress IsNot Nothing AndAlso IsKeyboardFocused Then
            Keyboard.Focus(mFocusBeforePress)
        End If

        mFocusBeforePress = Nothing
        OnFlyoutOpened(byKeyboard)
    End Sub


    ''' <summary>
    ''' Close the flyout if it is open.
    ''' </summary>
    Public Sub CloseFlyout()
        If IsFlyoutOpen Then SetCurrentValue(IsFlyoutOpenProperty, False)
    End Sub

#End Region


#Region " Overridables "

    ''' <summary>
    ''' The flyout opened or closed; when closed, it no longer takes the keys.
    ''' </summary>
    Protected Overridable Sub OnFlyoutOpenChanged(isOpen As Boolean)
    End Sub


    ''' <summary>
    ''' The flyout was opened by <see cref="OpenFlyout"/> (a click, Enter, Space, or the caller).
    ''' </summary>
    Protected Overridable Sub OnFlyoutOpened(byKeyboard As Boolean)
    End Sub


    ''' <summary>
    ''' A key of the window while the flyout is open for the keyboard, before any element sees it.
    ''' </summary>
    Protected Overridable Sub OnFlyoutKeyDown(args As KeyEventArgs)
    End Sub


    ''' <summary>
    ''' Whether a press on the part closes the flyout; True unless overridden.
    ''' </summary>
    Protected Overridable Function ClosesAfterClick(part As Object) As Boolean
        Return True
    End Function


    ''' <summary>
    ''' The top left corner of the flyout relative to the button's, in layout units.
    ''' </summary>
    Protected MustOverride Function GetFlyoutPlace(flyoutSize As Size) As Point

#End Region


#Region " Utility "

    ''' <summary>
    ''' The left edge of the button in <see cref="FlyoutBoundary"/>; Nothing when the boundary is not an ancestor.
    ''' </summary>
    Protected Function GetLeftInBoundary() As Double?
        Dim boundary = FlyoutBoundary
        If boundary Is Nothing OrElse Not boundary.IsAncestorOf(Me) Then Return Nothing

        Return TransformToAncestor(boundary).Transform(New Point(0, 0)).X
    End Function


    Protected Shared Function IsModifierKey(key As Key) As Boolean
        Select Case key
            Case Key.LeftCtrl, Key.RightCtrl, Key.LeftShift, Key.RightShift, Key.LeftAlt, Key.RightAlt, Key.System,
                 Key.LWin, Key.RWin
                Return True

            Case Else
                Return False
        End Select
    End Function


    ''' <summary>
    ''' The place from <see cref="GetFlyoutPlace"/>.
    ''' </summary>
    ''' <remarks>
    ''' The sizes come in the units of the pop-up (device pixels where the screen is scaled): the layout sizes are
    ''' converted by the ratio of the button's sizes.
    ''' </remarks>
    Private Function PlaceFlyout(popupSize As Size, targetSize As Size, offset As Point) As CustomPopupPlacement()
        Dim scale = If(ActualWidth > 0, targetSize.Width / ActualWidth, 1.0)
        Dim flyoutSize = If(mFlyoutBorder IsNot Nothing, mFlyoutBorder.DesiredSize, New Size(popupSize.Width / scale, popupSize.Height / scale))
        Dim place = GetFlyoutPlace(flyoutSize)

        Return {New CustomPopupPlacement(New Point(place.X * scale, place.Y * scale), PopupPrimaryAxis.Horizontal)}
    End Function


    ''' <summary>
    ''' Listen to the given window instead of the previous one; Nothing to stop listening.
    ''' </summary>
    Private Sub AttachWindow(wnd As Window)
        If wnd Is mWindow Then Return

        If mWindow IsNot Nothing Then
            mWindow.RemoveHandler(PreviewMouseDownEvent, mWindowMouseDownHandler)
            mWindow.RemoveHandler(PreviewKeyDownEvent, mWindowKeyDownHandler)
            RemoveHandler mWindow.Deactivated, AddressOf WindowChangedHandler
            RemoveHandler mWindow.LocationChanged, AddressOf WindowChangedHandler
            RemoveHandler mWindow.SizeChanged, AddressOf WindowSizeChangedHandler
        End If

        mWindow = wnd

        If mWindow IsNot Nothing Then
            mWindow.AddHandler(PreviewMouseDownEvent, mWindowMouseDownHandler, True)
            mWindow.AddHandler(PreviewKeyDownEvent, mWindowKeyDownHandler, True)
            AddHandler mWindow.Deactivated, AddressOf WindowChangedHandler
            AddHandler mWindow.LocationChanged, AddressOf WindowChangedHandler
            AddHandler mWindow.SizeChanged, AddressOf WindowSizeChangedHandler
        End If
    End Sub


    ''' <summary>
    ''' Whether the element is a part of the button or of its flyout.
    ''' </summary>
    Private Function IsAncestorOfSource(element As Object) As Boolean
        Dim vis = TryCast(element, Visual)

        Return vis IsNot Nothing AndAlso (IsAncestorOf(vis) OrElse IsInFlyout(vis))
    End Function


    ''' <summary>
    ''' Whether the element is a part of the flyout.
    ''' </summary>
    Protected Function IsInFlyout(element As Object) As Boolean
        Dim vis = TryCast(element, Visual)
        Dim child = FlyoutPopup?.Child

        Return vis IsNot Nothing AndAlso child IsNot Nothing AndAlso (vis Is child OrElse child.IsAncestorOf(vis))
    End Function


    Private Shared Function IsClickKey(key As Key) As Boolean
        Return key = Key.Enter OrElse key = Key.Space
    End Function

#End Region

End Class
