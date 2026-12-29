Imports NextPlayer


''' <summary>
''' The recent playlists store, with the file in memory; it can be made to fail.
''' </summary>
Friend Class TestRecentPlaylistStore
    Implements IRecentPlaylistStore

#Region " Fields "

    ''' <summary>
    ''' What the file holds; Nothing when nothing was ever stored.
    ''' </summary>
    Private mStored As List(Of RecentPlaylist)

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether the file cannot be read or written.
    ''' </summary>
    Public Property IsFailing As Boolean


    ''' <summary>
    ''' The stored paths in the stored order.
    ''' </summary>
    Public ReadOnly Property StoredPaths As List(Of String)
        Get
            Return If(mStored Is Nothing, New List(Of String)(), mStored.Select(Function(e) e.Path).ToList())
        End Get
    End Property

#End Region


#Region " IRecentPlaylistStore implementation "

    Public ReadOnly Property Exists As Boolean Implements IRecentPlaylistStore.Exists
        Get
            Return mStored IsNot Nothing
        End Get
    End Property


    Public Function Read() As List(Of RecentPlaylist) Implements IRecentPlaylistStore.Read
        If IsFailing Then Return Nothing

        Return CloneStored()
    End Function


    Public Function Change(apply As Action(Of List(Of RecentPlaylist))) As List(Of RecentPlaylist) Implements IRecentPlaylistStore.Change
        If IsFailing Then Return Nothing

        Dim entries = CloneStored()
        apply(entries)
        mStored = entries.Select(Function(e) e.CloneStored()).ToList()

        Return CloneStored()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' Put the entries in the file, as if another player had written them.
    ''' </summary>
    Public Sub SetStored(ParamArray entries As RecentPlaylist())
        mStored = entries.Select(Function(e) e.CloneStored()).ToList()
    End Sub

#End Region


#Region " Utility "

    Private Function CloneStored() As List(Of RecentPlaylist)
        Return If(mStored Is Nothing, New List(Of RecentPlaylist)(), mStored.Select(Function(e) e.CloneStored()).ToList())
    End Function

#End Region

End Class
