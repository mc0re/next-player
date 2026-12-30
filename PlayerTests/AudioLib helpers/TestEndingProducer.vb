Imports AudioPlayerLibrary


''' <summary>
''' A producer that ends on the player thread right after the playback worker has read that it plays: the read sees
''' True, the position read after it sees the start position.
''' </summary>
Friend Class TestEndingProducer
    Inherits TestPlayerProducer
    Implements IPlayerAction

#Region " Properties "

    ''' <summary>
    ''' Whether the next read of <see cref="IsPlaying"/> through the interface ends the producer after the read.
    ''' </summary>
    Public Property IsEndingAtNextRead As Boolean

#End Region


#Region " IPlayerAction implementation "

    Public Shadows Property IsPlaying As Boolean Implements IPlayerAction.IsPlaying
        Get
            Dim value = MyBase.IsPlaying

            If IsEndingAtNextRead AndAlso value Then
                IsEndingAtNextRead = False
                ReachEnd()
            End If

            Return value
        End Get
        Set(value As Boolean)
            Throw New NotSupportedException("The state of a producer is set by its own start and stop.")
        End Set
    End Property

#End Region

End Class
