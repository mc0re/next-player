''' <summary>
''' The caches of the open playlist's files: their bytes (<see cref="FileCache"/>) and their waveforms
''' (<see cref="WaveformStorage"/>).
''' </summary>
Public NotInheritable Class PlaylistCaches

#Region " Init and clean-up "

    Private Sub New()
        ' Shared members only
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Empty the caches for a playlist that replaces the open one: its rows compute their waveforms again, which reads
    ''' their files into the cache, so the cache size and the work indicator follow the new playlist.
    ''' </summary>
    ''' <remarks>UI thread. Only once the open playlist is replaced: a load that fails keeps it with its caches.</remarks>
    Public Shared Sub Clear()
        FileCache.Instance.Clear()
        WaveformStorage.ClearCache()
    End Sub

#End Region

End Class
