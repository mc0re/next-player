Imports System.ComponentModel
Imports System.Windows.Controls.Primitives
Imports System.Windows.Threading


''' <summary>
''' "Load a playlist": a click opens a flyout below it, as wide as <see cref="FlyoutButton.FlyoutBoundary"/>, with
''' "Browse..." (the file dialog) and the recent playlists (<see cref="RecentPlaylistRow"/>s of
''' <see cref="ItemsSource"/>).
''' </summary>
''' <remarks>
''' Opened for the keyboard (<see cref="FlyoutButton.OpenFlyout"/> with True: a key or a voice command of the window,
''' Enter or Space on the button) the flyout takes the keys of the window while the focus stays where it is: Up / Down
''' (round the ends), Home / End choose the row - a row that can neither be loaded nor removed is skipped -, Left /
''' Right the pin and "remove", Enter presses the part under the cursor, Delete removes the row, Esc closes; Tab, Alt
''' and the media keys close it and go on; any other key, Space too, does nothing. A press on a pin or on "remove"
''' leaves the flyout open; the cursor stays on its playlist.
''' </remarks>
Public Class RecentPlaylistsButton
    Inherits FlyoutButton

#Region " Fields "

    ''' <summary>
    ''' The keyboard cursor: the row (0 is "Browse...") and its column; -1 while there is none.
    ''' </summary>
    Private mCursorRow As Integer = -1


    Private mCursorColumn As Integer = -1

#End Region


#Region " ItemsSource dependency property "

    Public Shared ReadOnly ItemsSourceProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ItemsSource), GetType(IEnumerable), GetType(RecentPlaylistsButton),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The recent playlists")>
    Public Property ItemsSource As IEnumerable
        Get
            Return CType(GetValue(ItemsSourceProperty), IEnumerable)
        End Get
        Set(value As IEnumerable)
            SetValue(ItemsSourceProperty, value)
        End Set
    End Property

#End Region


#Region " Overrides "

    Protected Overrides Sub OnFlyoutOpenChanged(isOpen As Boolean)
        If Not isOpen Then
            SetCursor(-1, -1)
        End If
    End Sub


    ''' <summary>
    ''' Opened for the keyboard: the cursor on the first playlist that can be loaded, once the rows exist.
    ''' </summary>
    Protected Overrides Sub OnFlyoutOpened(byKeyboard As Boolean)
        If Not byKeyboard Then Return

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, New Action(AddressOf PlaceInitialCursor))
    End Sub


    Protected Overrides Function ClosesAfterClick(part As Object) As Boolean
        Return Not RecentPlaylistRow.IsStayOpenPart(part)
    End Function


    Protected Overrides Sub OnFlyoutKeyDown(args As KeyEventArgs)
        Select Case args.Key
            Case Key.Escape
                CloseFlyout()
                args.Handled = True

            Case Key.Enter
                PressAtCursor(mCursorColumn)
                args.Handled = True

            Case Key.Delete
                PressAtCursor(RecentPlaylistRow.RemoveColumn)
                args.Handled = True

            Case Key.Up, Key.Down, Key.Home, Key.End, Key.Left, Key.Right
                Dim rows = GetRows()
                Dim cursor = MoveCursor(args.Key, rows.Count, mCursorRow, mCursorColumn,
                                        Function(r, c) rows(r).IsColumnEnabled(c))
                SetCursor(cursor.Row, cursor.Column)
                args.Handled = True

            Case Key.Tab, Key.System, Key.MediaNextTrack, Key.MediaPreviousTrack, Key.MediaPlayPause, Key.MediaStop
                CloseFlyout()

            Case Else
                If IsModifierKey(args.Key) Then Return

                args.Handled = True
        End Select
    End Sub


    ''' <summary>
    ''' Below the button, at the left edge of the boundary.
    ''' </summary>
    Protected Overrides Function GetFlyoutPlace(flyoutSize As Size) As Point
        Return New Point(-GetLeftInBoundary().GetValueOrDefault(), ActualHeight + FlyoutGap)
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' The rows of the flyout in their order: "Browse..." first.
    ''' </summary>
    Public Function GetRows() As IList(Of RecentPlaylistRow)
        Dim content = FlyoutPopup?.Child
        If content Is Nothing Then Return New RecentPlaylistRow() {}

        Return FindMeAndVisualChildren(Of RecentPlaylistRow)(content).ToList()
    End Function


    ''' <summary>
    ''' Whether the keyboard cursor stops at the row: its row part or its "remove" can be pressed.
    ''' </summary>
    Public Shared Function TakesCursor(row As Integer, isEnabled As Func(Of Integer, Integer, Boolean)) As Boolean
        Return isEnabled(row, RecentPlaylistRow.RowColumn) OrElse isEnabled(row, RecentPlaylistRow.RemoveColumn)
    End Function


    ''' <summary>
    ''' The cursor when the flyout opens for the keyboard: the first row after row 0 that can be loaded, else row 0,
    ''' else the first row that takes the cursor.
    ''' </summary>
    ''' <returns>(-1, -1) when no row takes it</returns>
    Public Shared Function GetInitialCursor(rowCount As Integer,
                                            isEnabled As Func(Of Integer, Integer, Boolean)) As (Row As Integer, Column As Integer)
        For row = 1 To rowCount - 1
            If isEnabled(row, RecentPlaylistRow.RowColumn) Then Return (row, RecentPlaylistRow.RowColumn)
        Next

        Return GetNearestCursor(rowCount, 0, RecentPlaylistRow.RowColumn, isEnabled)
    End Function


    ''' <summary>
    ''' The keyboard cursor after a key. Up / Down (round the ends), Home / End go to the next row that takes the cursor
    ''' and keep the column if it can be used there, else take the row, "remove" or the pin, the first that can be used;
    ''' Left / Right move to the next usable column of the row and stop at the ends.
    ''' </summary>
    ''' <param name="isEnabled">Whether a column of a row can be used</param>
    ''' <returns>The new row and column; the old ones for any other key or where there is nowhere to go.</returns>
    Public Shared Function MoveCursor(key As Key, rowCount As Integer, row As Integer, column As Integer,
                                      isEnabled As Func(Of Integer, Integer, Boolean)) As (Row As Integer, Column As Integer)
        If rowCount <= 0 OrElse row < 0 OrElse row >= rowCount Then Return (row, column)

        Select Case key
            Case Key.Up, Key.Down
                Dim direction = If(key = Key.Up, -1, 1)

                For offset = 1 To rowCount - 1
                    Dim candidate = (row + direction * offset + rowCount) Mod rowCount
                    If TakesCursor(candidate, isEnabled) Then Return (candidate, GetEntryColumn(candidate, column, isEnabled))
                Next

                Return (row, column)

            Case Key.Home, Key.End
                Dim rows = Enumerable.Range(0, rowCount)

                For Each candidate In If(key = Key.Home, rows, rows.Reverse())
                    If TakesCursor(candidate, isEnabled) Then Return (candidate, GetEntryColumn(candidate, column, isEnabled))
                Next

                Return (row, column)

            Case Key.Left, Key.Right
                Dim direction = If(key = Key.Left, -1, 1)
                Dim candidate = column + direction

                While candidate >= 0 AndAlso candidate < RecentPlaylistRow.ColumnCount
                    If isEnabled(row, candidate) Then Return (row, candidate)

                    candidate += direction
                End While

                Return (row, column)

            Case Else
                Return (row, column)
        End Select
    End Function


    ''' <summary>
    ''' The cursor at the row or, when it does not take the cursor, at the next one that does below it, else above it;
    ''' a row past the end counts as the last.
    ''' </summary>
    ''' <returns>(-1, -1) when no row takes it</returns>
    Public Shared Function GetNearestCursor(rowCount As Integer, row As Integer, column As Integer,
                                            isEnabled As Func(Of Integer, Integer, Boolean)) As (Row As Integer, Column As Integer)
        If rowCount <= 0 Then Return (-1, -1)

        Dim start = Math.Max(0, Math.Min(row, rowCount - 1))
        Dim candidates = Enumerable.Range(start, rowCount - start).Concat(Enumerable.Range(0, start).Reverse())

        For Each candidate In candidates
            If TakesCursor(candidate, isEnabled) Then Return (candidate, GetEntryColumn(candidate, column, isEnabled))
        Next

        Return (-1, -1)
    End Function

#End Region


#Region " Utility "

    Private Sub PlaceInitialCursor()
        If Not IsFlyoutOpen OrElse Not IsKeyboardMode Then Return

        Dim rows = GetRows()
        Dim cursor = GetInitialCursor(rows.Count, Function(r, c) rows(r).IsColumnEnabled(c))
        SetCursor(cursor.Row, cursor.Column)
    End Sub


    ''' <summary>
    ''' Put the cursor at the row and column and show the row.
    ''' </summary>
    Private Sub SetCursor(row As Integer, column As Integer)
        mCursorRow = row
        mCursorColumn = column
        Dim rows = GetRows()

        For i = 0 To rows.Count - 1
            rows(i).CursorColumn = If(i = row, column, -1)
        Next

        If row >= 0 AndAlso row < rows.Count Then
            rows(row).BringIntoView()
        End If
    End Sub


    ''' <summary>
    ''' Press a part of the row under the keyboard cursor, as a click would. After a pin or a remove the flyout stays
    ''' open and the cursor follows the playlist, or goes to the next row when it was removed.
    ''' </summary>
    Private Sub PressAtCursor(column As Integer)
        Dim rows = GetRows()
        If mCursorRow < 0 OrElse mCursorRow >= rows.Count OrElse Not rows(mCursorRow).IsColumnEnabled(column) Then Return

        Dim row = rows(mCursorRow)
        Dim part = row.GetPart(column)
        Dim item = row.CommandParameter
        Dim cursorRow = mCursorRow
        ExecuteCommand(part)

        If ClosesAfterClick(part) Then
            CloseFlyout()
            Return
        End If

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, New Action(Sub() FollowCursor(item, cursorRow, column)))
    End Sub


    ''' <summary>
    ''' The cursor back on the playlist after its rows changed; at the old place when it is gone.
    ''' </summary>
    Private Sub FollowCursor(item As Object, oldRow As Integer, column As Integer)
        If Not IsFlyoutOpen Then Return

        Dim rows = GetRows()
        Dim index = If(item Is Nothing, -1, rows.ToList().FindIndex(Function(r) r.CommandParameter Is item))
        Dim cursor = GetNearestCursor(rows.Count, If(index >= 0, index, oldRow), column, Function(r, c) rows(r).IsColumnEnabled(c))
        SetCursor(cursor.Row, cursor.Column)
    End Sub


    ''' <summary>
    ''' Run the command of a part with its parameter, a routed command from the part.
    ''' </summary>
    Private Shared Sub ExecuteCommand(part As ButtonBase)
        Dim parameter = part.CommandParameter
        Dim routed = TryCast(part.Command, RoutedCommand)

        If routed IsNot Nothing Then
            If routed.CanExecute(parameter, part) Then
                routed.Execute(parameter, part)
            End If
        ElseIf part.Command IsNot Nothing AndAlso part.Command.CanExecute(parameter) Then
            part.Command.Execute(parameter)
        End If
    End Sub


    ''' <summary>
    ''' The column the cursor takes on arriving at a row: the column it had where it can be used there, else the row,
    ''' "remove" or the pin, the first that can be used.
    ''' </summary>
    Private Shared Function GetEntryColumn(row As Integer, column As Integer, isEnabled As Func(Of Integer, Integer, Boolean)) As Integer
        If column >= 0 AndAlso column < RecentPlaylistRow.ColumnCount AndAlso isEnabled(row, column) Then Return column

        For Each candidate In {RecentPlaylistRow.RowColumn, RecentPlaylistRow.RemoveColumn, RecentPlaylistRow.PinColumn}
            If isEnabled(row, candidate) Then Return candidate
        Next

        Return RecentPlaylistRow.RowColumn
    End Function

#End Region

End Class
