''' <summary>
''' Where the recent playlists are kept; more than one player may use it at a time.
''' </summary>
''' <remarks>
''' A change is applied to what is stored at that moment, not to the caller's copy: what another player added or
''' removed in between is kept. Never throws for a file that cannot be read or written.
''' </remarks>
Public Interface IRecentPlaylistStore

    ''' <summary>
    ''' Whether anything was ever stored.
    ''' </summary>
    ReadOnly Property Exists As Boolean


    ''' <summary>
    ''' The stored entries: empty when there are none or they cannot be understood; Nothing when the store could not
    ''' be read (the caller keeps what it has).
    ''' </summary>
    Function Read() As List(Of RecentPlaylist)


    ''' <summary>
    ''' Apply one change to the stored entries, so that no other player changes them in between, and store the result.
    ''' </summary>
    ''' <param name="apply">Changes the list it is given (the stored entries)</param>
    ''' <returns>The entries as stored; Nothing when the store could not be changed</returns>
    Function Change(apply As Action(Of List(Of RecentPlaylist))) As List(Of RecentPlaylist)

End Interface
