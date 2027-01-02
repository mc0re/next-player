Imports NextPlayer


<TestClass>
<TestCategory("Audio configuration")>
Public Class EnvironmentOrderRulesTest

#Region " Tests "

    <TestMethod>
    Public Sub EnvironmentOrder_RowNames_PlaylistOrderThenLocalOnlySorted()
        Dim playlistNames As New List(Of String) From {"Show", "Rehearsal", "Default"}
        Dim localNames As New List(Of String) From {"Zeta", "Default", "Alpha", "Show"}

        Dim result = EnvironmentOrderRules.GetRowNames(playlistNames, localNames)

        CollectionAssert.AreEqual({"Show", "Rehearsal", "Default", "Alpha", "Zeta"}, result)
    End Sub


    <TestMethod>
    Public Sub EnvironmentOrder_RowNames_DuplicateNames_Once()
        Dim playlistNames As New List(Of String) From {"A", "B"}
        Dim localNames As New List(Of String) From {"C", "C", "A"}

        Dim result = EnvironmentOrderRules.GetRowNames(playlistNames, localNames)

        CollectionAssert.AreEqual({"A", "B", "C"}, result)
    End Sub


    <TestMethod>
    Public Sub EnvironmentOrder_RowNames_NoPlaylistNames_LocalSorted()
        Dim playlistNames As New List(Of String)()
        Dim localNames As New List(Of String) From {"b", "a"}

        Dim result = EnvironmentOrderRules.GetRowNames(playlistNames, localNames)

        CollectionAssert.AreEqual({"a", "b"}, result)
    End Sub


    <TestMethod>
    <DataRow("A", -1, False)>
    <DataRow("A", 1, True)>
    <DataRow("B", -1, True)>
    <DataRow("B", 1, True)>
    <DataRow("C", 1, False)>
    <DataRow("C", -1, True)>
    <DataRow("X", -1, False)>
    <DataRow("B", 0, False)>
    Public Sub EnvironmentOrder_CanMove(envName As String, offset As Integer, expected As Boolean)
        Dim playlistNames As New List(Of String) From {"A", "B", "C"}

        Assert.AreEqual(expected, EnvironmentOrderRules.CanMove(playlistNames, envName, offset))
    End Sub

#End Region

End Class
