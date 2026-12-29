Imports System.ComponentModel
Imports System.Windows.Automation.Peers
Imports System.Windows.Automation.Provider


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
Public Class AddFlyoutButton
    Inherits FlyoutButton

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


#Region " Fields "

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


#Region " Overrides "

    Public Overrides Sub OnApplyTemplate()
        If FlyoutPopup IsNot Nothing AndAlso FlyoutPopup.Child IsNot Nothing Then
            FlyoutPopup.Child.RemoveHandler(PreviewMouseMoveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
            FlyoutPopup.Child.RemoveHandler(MouseLeaveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
        End If

        MyBase.OnApplyTemplate()

        If FlyoutPopup IsNot Nothing AndAlso FlyoutPopup.Child IsNot Nothing Then
            FlyoutPopup.Child.AddHandler(PreviewMouseMoveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
            FlyoutPopup.Child.AddHandler(MouseLeaveEvent, New MouseEventHandler(AddressOf FlyoutMouseHandler))
        End If
    End Sub


    ''' <summary>
    ''' The keys of a flyout opened with the keyboard: the button has the focus.
    ''' </summary>
    Protected Overrides Sub OnPreviewKeyDown(e As KeyEventArgs)
        MyBase.OnPreviewKeyDown(e)
        If e.Handled OrElse Not IsFlyoutOpen OrElse Not IsKeyboardMode Then Return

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


    Protected Overrides Sub OnLostKeyboardFocus(e As KeyboardFocusChangedEventArgs)
        MyBase.OnLostKeyboardFocus(e)
        UpdateHinting()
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


    Protected Overrides Sub OnFlyoutOpenChanged(isOpen As Boolean)
        If Not isOpen Then
            SetCursor(-1, -1)
        End If

        UpdatePreview()
        [RaiseEvent](New RoutedEventArgs(FlyoutStateChangedEvent, Me))
    End Sub


    ''' <summary>
    ''' Opened with Enter or Space: the cursor on the first row.
    ''' </summary>
    Protected Overrides Sub OnFlyoutOpened(byKeyboard As Boolean)
        If byKeyboard Then
            SetCursor(0, 0)
        End If
    End Sub


    ''' <summary>
    ''' Above the button, its left edge at the button's unless the flyout would pass the boundary's right edge.
    ''' </summary>
    Protected Overrides Function GetFlyoutPlace(flyoutSize As Size) As Point
        Dim buttonLeft = GetLeftInBoundary()
        Dim left = If(buttonLeft.HasValue, GetFlyoutLeft(buttonLeft.Value, FlyoutBoundary.ActualWidth, flyoutSize.Width), 0.0)

        Return New Point(left, -(flyoutSize.Height + FlyoutGap))
    End Function

#End Region


#Region " Event listeners "

    Private Sub FlyoutMouseHandler(sender As Object, args As MouseEventArgs)
        UpdatePreview()
    End Sub

#End Region


#Region " API "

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

#End Region

End Class
