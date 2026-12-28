Imports System.ComponentModel
Imports System.Windows.Automation.Peers
Imports System.Windows.Automation.Provider
Imports System.Windows.Controls.Primitives
Imports System.Windows.Media


''' <summary>
''' A group button of the add bar: a click opens a flyout of <see cref="AddFlyoutRow"/>s above it.
''' </summary>
''' <remarks>
''' Opened with the pointer or by UI Automation, the flyout never takes the keyboard: the focus goes back where it was,
''' a key closes the flyout and then does what it always does, Esc only closes it. Opened with Enter or Space, the
''' keyboard works the flyout while the focus stays on the button: Up / Down / Home / End choose the row, Left / Right
''' the place buttons, Enter / Space add, Esc closes, Tab closes and moves on. The flyout also closes after an add, with
''' a press anywhere else in the window, and when the window is deactivated, moved or resized. The pop-up never takes
''' the mouse capture, so the press that closes it still reaches its target.
''' </remarks>
<TemplatePart(Name:="PART_Popup", Type:=GetType(Popup))>
<TemplatePart(Name:="PART_FlyoutBorder", Type:=GetType(FrameworkElement))>
Public Class AddFlyoutButton
    Inherits Button

#Region " FlyoutStateChanged routed event "

    Public Shared ReadOnly FlyoutStateChangedEvent As RoutedEvent = EventManager.RegisterRoutedEvent(
        NameOf(FlyoutStateChanged), RoutingStrategy.Bubble, GetType(RoutedEventHandler), GetType(AddFlyoutButton))


    ''' <summary>
    ''' Raised when <see cref="IsFlyoutOpen"/>, <see cref="PreviewParameter"/> or <see cref="IsHinting"/> changes.
    ''' </summary>
    Public Custom Event FlyoutStateChanged As RoutedEventHandler
        AddHandler(ByVal value As RoutedEventHandler)
            Me.AddHandler(FlyoutStateChangedEvent, value)
        End AddHandler

        RemoveHandler(ByVal value As RoutedEventHandler)
            Me.RemoveHandler(FlyoutStateChangedEvent, value)
        End RemoveHandler

        RaiseEvent(ByVal sender As Object, ByVal e As RoutedEventArgs)
            Me.RaiseEvent(e)
        End RaiseEvent
    End Event

#End Region


#Region " Constants "

    ''' <summary>
    ''' The gap between the flyout and the button.
    ''' </summary>
    Private Const FlyoutGap = 2.0

#End Region


#Region " Fields "

    ''' <summary>
    ''' The pop-up of the template; Nothing before the template is applied.
    ''' </summary>
    Private mPopup As Popup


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


    ''' <summary>
    ''' Whether the open flyout was opened with the keyboard and takes its keys.
    ''' </summary>
    Private mIsKeyboardMode As Boolean


    Private mIsToolTipOpen As Boolean


    ''' <summary>
    ''' The keyboard cursor: the row and its column (0 the row, 1 to 3 a place button); -1 while there is none.
    ''' </summary>
    Private mCursorRow As Integer = -1


    Private mCursorColumn As Integer = -1

#End Region


#Region " FlyoutContent dependency property "

    Public Shared ReadOnly FlyoutContentProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(FlyoutContent), GetType(Object), GetType(AddFlyoutButton),
        New PropertyMetadata(Nothing))


    ''' <summary>
    ''' The content of the flyout: one <see cref="AddFlyoutRow"/> or a panel of them.
    ''' </summary>
    <Category("Common Properties"), Description("The rows of the flyout")>
    Public Property FlyoutContent As Object
        Get
            Return GetValue(FlyoutContentProperty)
        End Get
        Set(value As Object)
            SetValue(FlyoutContentProperty, value)
        End Set
    End Property

#End Region


#Region " FlyoutBoundary dependency property "

    Public Shared ReadOnly FlyoutBoundaryProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(FlyoutBoundary), GetType(FrameworkElement), GetType(AddFlyoutButton),
        New PropertyMetadata(Nothing))


    <Category("Layout"), Description("The element whose right edge the flyout does not pass")>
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
        NameOf(IsFlyoutOpen), GetType(Boolean), GetType(AddFlyoutButton),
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
        Dim this = CType(obj, AddFlyoutButton)

        If Not CBool(args.NewValue) Then
            this.mIsKeyboardMode = False
            this.SetCursor(-1, -1)
        End If

        this.UpdatePreview()
        this.RaiseEvent(New RoutedEventArgs(FlyoutStateChangedEvent, this))
    End Sub

#End Region


#Region " PreviewParameter read-only dependency property "

    Private Shared ReadOnly PreviewParameterPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(PreviewParameter), GetType(Object), GetType(AddFlyoutButton),
        New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf StateChanged)))


    Public Shared ReadOnly PreviewParameterProperty As DependencyProperty = PreviewParameterPropertyKey.DependencyProperty


    ''' <summary>
    ''' The command parameter of the place button under the pointer or the keyboard cursor; Nothing for the row or none.
    ''' </summary>
    <Category("Common Properties"), Description("The place an add would take now; Nothing for the default place")>
    Public Property PreviewParameter As Object
        Get
            Return GetValue(PreviewParameterProperty)
        End Get
        Private Set(value As Object)
            SetValue(PreviewParameterPropertyKey, value)
        End Set
    End Property


    Private Shared Sub StateChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AddFlyoutButton)
        this.RaiseEvent(New RoutedEventArgs(FlyoutStateChangedEvent, this))
    End Sub

#End Region


#Region " IsHinting read-only dependency property "

    Private Shared ReadOnly IsHintingPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsHinting), GetType(Boolean), GetType(AddFlyoutButton),
        New PropertyMetadata(False, New PropertyChangedCallback(AddressOf StateChanged)))


    Public Shared ReadOnly IsHintingProperty As DependencyProperty = IsHintingPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Whether the button shows its tool tip or has the keyboard focus")>
    Public Property IsHinting As Boolean
        Get
            Return CBool(GetValue(IsHintingProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsHintingPropertyKey, value)
        End Set
    End Property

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

        If mPopup IsNot Nothing AndAlso mPopup.Child IsNot Nothing Then
            mPopup.Child.RemoveHandler(PreviewMouseMoveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
            mPopup.Child.RemoveHandler(MouseLeaveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
        End If

        mPopup = TryCast(GetTemplateChild("PART_Popup"), Popup)
        mFlyoutBorder = TryCast(GetTemplateChild("PART_FlyoutBorder"), FrameworkElement)
        If mPopup Is Nothing Then Return

        mPopup.Placement = PlacementMode.Custom
        mPopup.CustomPopupPlacementCallback = AddressOf PlaceFlyout

        If mPopup.Child IsNot Nothing Then
            mPopup.Child.AddHandler(PreviewMouseMoveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
            mPopup.Child.AddHandler(MouseLeaveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
        End If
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
    ''' The keys of a flyout opened with the keyboard.
    ''' </summary>
    Protected Overrides Sub OnPreviewKeyDown(e As KeyEventArgs)
        MyBase.OnPreviewKeyDown(e)
        If e.Handled OrElse Not IsFlyoutOpen OrElse Not mIsKeyboardMode Then Return

        Select Case e.Key
            Case Key.Escape
                CloseFlyout()
                e.Handled = True

            Case Key.Enter, Key.Space
                AddAtCursor()
                e.Handled = True

            Case Key.Up, Key.Down, Key.Home, Key.End, Key.Left, Key.Right
                Dim rows = GetRows()
                Dim defaultColumn = If(rows.Count > 0, rows(0).GetDefaultColumn(), 0)
                Dim cursor = MoveCursor(e.Key, rows.Count, mCursorRow, mCursorColumn, defaultColumn,
                                        Function(r, c) rows(r).IsColumnEnabled(c))
                SetCursor(cursor.Row, cursor.Column)
                e.Handled = True
        End Select
    End Sub


    Protected Overrides Sub OnGotKeyboardFocus(e As KeyboardFocusChangedEventArgs)
        MyBase.OnGotKeyboardFocus(e)
        UpdateHinting()
    End Sub


    ''' <summary>
    ''' Tab or a click elsewhere: a flyout worked by the keyboard closes.
    ''' </summary>
    Protected Overrides Sub OnLostKeyboardFocus(e As KeyboardFocusChangedEventArgs)
        MyBase.OnLostKeyboardFocus(e)
        UpdateHinting()

        If mIsKeyboardMode Then
            CloseFlyout()
        End If
    End Sub


    Protected Overrides Sub OnToolTipOpening(e As ToolTipEventArgs)
        MyBase.OnToolTipOpening(e)
        mIsToolTipOpen = True
        UpdateHinting()
    End Sub


    Protected Overrides Sub OnToolTipClosing(e As ToolTipEventArgs)
        MyBase.OnToolTipClosing(e)
        mIsToolTipOpen = False
        UpdateHinting()
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' A row or a place button was pressed: the flyout closes once its command has run.
    ''' </summary>
    Private Sub ItemClickHandler(sender As Object, args As RoutedEventArgs)
        If args.OriginalSource Is Me Then Return

        Dispatcher.BeginInvoke(New Action(AddressOf CloseFlyout))
    End Sub


    Private Sub FlyoutMouseHandler(sender As Object, args As MouseEventArgs)
        UpdatePreview()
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
    ''' A flyout opened with the pointer: a key closes it and goes on, Esc only closes it.
    ''' </summary>
    Private Sub WindowPreviewKeyDownHandler(sender As Object, args As KeyEventArgs)
        If Not IsFlyoutOpen OrElse mIsKeyboardMode OrElse IsModifierKey(args.Key) Then Return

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
    ''' Close the flyout if it is open.
    ''' </summary>
    Public Sub CloseFlyout()
        If IsFlyoutOpen Then SetCurrentValue(IsFlyoutOpenProperty, False)
    End Sub


    ''' <summary>
    ''' The rows of the flyout: the content itself or the rows of a panel.
    ''' </summary>
    Public Function GetRows() As IList(Of AddFlyoutRow)
        Dim row = TryCast(FlyoutContent, AddFlyoutRow)
        If row IsNot Nothing Then Return {row}

        Dim panel = TryCast(FlyoutContent, Panel)
        If panel Is Nothing Then Return New AddFlyoutRow() {}

        Return panel.Children.OfType(Of AddFlyoutRow)().ToList()
    End Function


    ''' <summary>
    ''' The keyboard cursor after a key. Up / Down (round the ends), Home / End change the row and keep the column if it
    ''' can be used there, else go to the row column; Left / Right move to the next usable place column and stop at the
    ''' ends; from the row column they start beside the default place.
    ''' </summary>
    ''' <param name="column">0 the row, 1 to 3 its place buttons</param>
    ''' <param name="defaultColumn">The column of the default place; 0 when none</param>
    ''' <param name="isEnabled">Whether a column of a row can be used</param>
    ''' <returns>The new row and column; the old ones for any other key or where there is nowhere to go.</returns>
    Public Shared Function MoveCursor(key As Key, rowCount As Integer, row As Integer, column As Integer,
                                      defaultColumn As Integer,
                                      isEnabled As Func(Of Integer, Integer, Boolean)) As (Row As Integer, Column As Integer)
        If rowCount <= 0 OrElse row < 0 OrElse row >= rowCount Then Return (row, column)

        Dim newRow As Integer

        Select Case key
            Case Key.Up
                newRow = (row - 1 + rowCount) Mod rowCount

            Case Key.Down
                newRow = (row + 1) Mod rowCount

            Case Key.Home
                newRow = 0

            Case Key.End
                newRow = rowCount - 1

            Case Key.Left, Key.Right
                Dim direction = If(key = Key.Left, -1, 1)
                Dim start = If(column > 0, column, If(defaultColumn > 0, defaultColumn, If(direction > 0, 0, AddFlyoutRow.ColumnCount)))
                Dim candidate = start + direction

                While candidate >= 1 AndAlso candidate < AddFlyoutRow.ColumnCount
                    If isEnabled(row, candidate) Then Return (row, candidate)

                    candidate += direction
                End While

                Return (row, column)

            Case Else
                Return (row, column)
        End Select

        Dim newColumn = If(column > 0 AndAlso Not isEnabled(newRow, column), 0, Math.Max(column, 0))

        Return (newRow, newColumn)
    End Function


    ''' <summary>
    ''' The left edge of the flyout relative to its button: aligned with the button, moved left where it would pass the
    ''' right edge of the boundary, never past its left edge.
    ''' </summary>
    ''' <param name="buttonLeft">The left edge of the button in the boundary</param>
    Public Shared Function GetFlyoutLeft(buttonLeft As Double, boundaryWidth As Double, flyoutWidth As Double) As Double
        Return Math.Max(-buttonLeft, Math.Min(0, boundaryWidth - flyoutWidth - buttonLeft))
    End Function

#End Region


#Region " Utility "

    Private Sub OpenFlyout(byKeyboard As Boolean)
        mIsKeyboardMode = byKeyboard
        CommandManager.InvalidateRequerySuggested()
        SetCurrentValue(IsFlyoutOpenProperty, True)

        If byKeyboard Then
            SetCursor(0, 0)
        ElseIf mFocusBeforePress IsNot Nothing AndAlso IsKeyboardFocused Then
            Keyboard.Focus(mFocusBeforePress)
        End If

        mFocusBeforePress = Nothing
    End Sub


    Private Sub SetCursor(row As Integer, column As Integer)
        mCursorRow = row
        mCursorColumn = column
        Dim rows = GetRows()

        For i = 0 To rows.Count - 1
            rows(i).CursorColumn = If(i = row, column, -1)
        Next

        UpdatePreview()
    End Sub


    ''' <summary>
    ''' Press the part under the keyboard cursor, as a click would: its command runs, the flyout closes.
    ''' </summary>
    Private Sub AddAtCursor()
        Dim rows = GetRows()
        If mCursorRow < 0 OrElse mCursorRow >= rows.Count Then Return

        Dim part = rows(mCursorRow).GetPart(mCursorColumn)
        If part Is Nothing OrElse Not part.IsEnabled Then Return

        Dim invoker = TryCast(UIElementAutomationPeer.CreatePeerForElement(part), IInvokeProvider)
        invoker?.Invoke()
    End Sub


    ''' <summary>
    ''' The place under the pointer, else under the keyboard cursor.
    ''' </summary>
    Private Sub UpdatePreview()
        Dim parameter As Object = Nothing

        If IsFlyoutOpen Then
            Dim rows = GetRows()

            For Each row In rows
                parameter = row.GetHoveredPlaceParameter()
                If parameter IsNot Nothing Then Exit For
            Next

            If parameter Is Nothing AndAlso mCursorRow >= 0 AndAlso mCursorRow < rows.Count AndAlso mCursorColumn > 0 Then
                Dim part = rows(mCursorRow).GetPart(mCursorColumn)

                If part IsNot Nothing AndAlso part.IsEnabled Then
                    parameter = part.CommandParameter
                End If
            End If
        End If

        PreviewParameter = parameter
    End Sub


    Private Sub UpdateHinting()
        IsHinting = IsKeyboardFocused OrElse mIsToolTipOpen
    End Sub


    ''' <summary>
    ''' Above the button, its left edge at the button's unless the flyout would pass the boundary's right edge.
    ''' </summary>
    ''' <remarks>
    ''' The sizes come in the units of the pop-up (device pixels where the screen is scaled): the layout sizes are
    ''' converted by the ratio of the button's sizes.
    ''' </remarks>
    Private Function PlaceFlyout(popupSize As Size, targetSize As Size, offset As Point) As CustomPopupPlacement()
        Dim scale = If(ActualWidth > 0, targetSize.Width / ActualWidth, 1.0)
        Dim flyoutSize = If(mFlyoutBorder IsNot Nothing, mFlyoutBorder.DesiredSize, New Size(popupSize.Width / scale, popupSize.Height / scale))
        Dim left = 0.0
        Dim boundary = FlyoutBoundary

        If boundary IsNot Nothing AndAlso boundary.IsAncestorOf(Me) Then
            Dim buttonLeft = TransformToAncestor(boundary).Transform(New Point(0, 0)).X
            left = GetFlyoutLeft(buttonLeft, boundary.ActualWidth, flyoutSize.Width)
        End If

        Dim top = -(flyoutSize.Height + FlyoutGap)

        Return {New CustomPopupPlacement(New Point(left * scale, top * scale), PopupPrimaryAxis.Horizontal)}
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
    Private Function IsInFlyout(element As Object) As Boolean
        Dim vis = TryCast(element, Visual)
        Dim child = mPopup?.Child

        Return vis IsNot Nothing AndAlso child IsNot Nothing AndAlso (vis Is child OrElse child.IsAncestorOf(vis))
    End Function


    Private Shared Function IsClickKey(key As Key) As Boolean
        Return key = Key.Enter OrElse key = Key.Space
    End Function


    Private Shared Function IsModifierKey(key As Key) As Boolean
        Select Case key
            Case Key.LeftCtrl, Key.RightCtrl, Key.LeftShift, Key.RightShift, Key.LeftAlt, Key.RightAlt, Key.System,
                 Key.LWin, Key.RWin
                Return True

            Case Else
                Return False
        End Select
    End Function

#End Region

End Class
