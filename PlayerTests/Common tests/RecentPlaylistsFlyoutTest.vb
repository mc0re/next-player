Imports System.Windows.Input
Imports WpfResources


' A layout lists the rows separated by "|", each as the columns that can be used: 0 the row, 1 the pin, 2 "remove".
' "0|1|012|12|012": "From file...", the open playlist (pin only), a playlist, a file not found, a playlist.
<TestClass>
<TestCategory("Controls")>
Public Class RecentPlaylistsFlyoutTest

    <TestMethod>
    <DataRow(Key.Down, "0|1|012|12|012", 0, 0, 2, 0)>
    <DataRow(Key.Up, "0|1|012|12|012", 0, 0, 4, 0)>
    <DataRow(Key.Down, "0|1|012|12|012", 4, 0, 0, 0)>
    <DataRow(Key.Up, "0|1|012|12|012", 2, 0, 0, 0)>
    <DataRow(Key.Down, "0|1|012|12|012", 2, 0, 3, 2)>
    <DataRow(Key.Down, "0|1|012|12|012", 2, 1, 3, 1)>
    <DataRow(Key.Down, "0|1|012|12|012", 3, 2, 4, 2)>
    <DataRow(Key.Home, "0|1|012|12|012", 4, 2, 0, 0)>
    <DataRow(Key.End, "0|1|012|12|012", 0, 0, 4, 0)>
    <DataRow(Key.Right, "0|1|012|12|012", 2, 0, 2, 1)>
    <DataRow(Key.Right, "0|1|012|12|012", 2, 2, 2, 2)>
    <DataRow(Key.Left, "0|1|012|12|012", 2, 0, 2, 0)>
    <DataRow(Key.Left, "0|1|012|12|012", 2, 2, 2, 1)>
    <DataRow(Key.Left, "0|1|012|12|012", 3, 1, 3, 1)>
    <DataRow(Key.Right, "0|1|012|12|012", 3, 1, 3, 2)>
    <DataRow(Key.Right, "0|1|012|12|012", 0, 0, 0, 0)>
    <DataRow(Key.Right, "0|02", 1, 0, 1, 2)>
    <DataRow(Key.Down, "0|1", 0, 0, 0, 0)>
    <DataRow(Key.A, "0|1|012|12|012", 2, 1, 2, 1)>
    <DataRow(Key.Space, "0|1|012|12|012", 2, 0, 2, 0)>
    <DataRow(Key.Down, "", 0, 0, 0, 0)>
    Public Sub MoveCursor_Key_Ok(key As Key, layout As String, row As Integer, column As Integer,
                                 expectedRow As Integer, expectedColumn As Integer)
        Dim rows = ParseLayout(layout)

        Dim cursor = RecentPlaylistsButton.MoveCursor(key, rows.Length, row, column, IsEnabled(rows))

        Assert.AreEqual((expectedRow, expectedColumn), cursor)
    End Sub


    <TestMethod>
    <DataRow("0|1|012|12|012", 2, 0)>
    <DataRow("0|1|12", 0, 0)>
    <DataRow("0", 0, 0)>
    <DataRow("|12|012", 2, 0)>
    <DataRow("|12", 1, 2)>
    <DataRow("|", -1, -1)>
    <DataRow("", -1, -1)>
    Public Sub GetInitialCursor_Layout_Ok(layout As String, expectedRow As Integer, expectedColumn As Integer)
        Dim rows = ParseLayout(layout)

        Dim cursor = RecentPlaylistsButton.GetInitialCursor(rows.Length, IsEnabled(rows))

        Assert.AreEqual((expectedRow, expectedColumn), cursor)
    End Sub


    <TestMethod>
    <DataRow("0|1|012|12|012", 1, 2, 2, 2)>
    <DataRow("0|1|012|12|012", 3, 0, 3, 2)>
    <DataRow("0|1|012|12|012", 5, 2, 4, 2)>
    <DataRow("0|012|1", 2, 2, 1, 2)>
    <DataRow("0|1", 1, 0, 0, 0)>
    <DataRow("1", 0, 0, -1, -1)>
    <DataRow("", 0, 0, -1, -1)>
    Public Sub GetNearestCursor_Row_Ok(layout As String, row As Integer, column As Integer,
                                       expectedRow As Integer, expectedColumn As Integer)
        Dim rows = ParseLayout(layout)

        Dim cursor = RecentPlaylistsButton.GetNearestCursor(rows.Length, row, column, IsEnabled(rows))

        Assert.AreEqual((expectedRow, expectedColumn), cursor)
    End Sub


    Private Shared Function ParseLayout(layout As String) As String()
        Return If(layout.Length = 0, New String() {}, layout.Split("|"c))
    End Function


    Private Shared Function IsEnabled(rows As String()) As Func(Of Integer, Integer, Boolean)
        Return Function(row, column) rows(row).Contains(CStr(column))
    End Function

End Class
