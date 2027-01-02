''' <summary>
''' The order of the rows of "Manage environments": the playlist's environments in their saved order, which decides the
''' one a playlist opens with, then the names only this computer has.
''' </summary>
Public NotInheritable Class EnvironmentOrderRules

#Region " API "

    ''' <summary>
    ''' The row names: <paramref name="playlistNames"/> in their order, then the other local names sorted by name.
    ''' </summary>
    Public Shared Function GetRowNames(playlistNames As IList(Of String), localNames As IEnumerable(Of String)) As List(Of String)
        Dim localOnly = localNames.Distinct().
            Where(Function(n) Not playlistNames.Contains(n)).
            OrderBy(Function(n) n, StringComparer.CurrentCulture)

        Return playlistNames.Distinct().Concat(localOnly).ToList()
    End Function


    ''' <summary>
    ''' Whether the named environment can move by <paramref name="offset"/> places among the playlist's names (-1 up,
    ''' +1 down); a name the playlist does not have cannot move.
    ''' </summary>
    Public Shared Function CanMove(playlistNames As IList(Of String), envName As String, offset As Integer) As Boolean
        Dim oldIdx = playlistNames.IndexOf(envName)
        Dim newIdx = oldIdx + offset

        Return oldIdx >= 0 AndAlso offset <> 0 AndAlso newIdx >= 0 AndAlso newIdx < playlistNames.Count
    End Function

#End Region

End Class
