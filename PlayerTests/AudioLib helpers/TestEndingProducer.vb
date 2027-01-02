''' <summary>
''' A producer that ends on the player thread right after the playback worker has read its position: the read
''' belongs to the run, the item's position afterwards is back at the start.
''' </summary>
Friend Class TestEndingProducer
    Inherits TestPlayerProducer

#Region " Properties "

    ''' <summary>
    ''' Whether the next position update of a tick ends the producer after the read.
    ''' </summary>
    Public Property IsEndingAtNextRead As Boolean

#End Region


#Region " PlayerAction overrides "

    Public Overrides Function UpdatePlayPosition() As TimeSpan?
        Dim position = MyBase.UpdatePlayPosition()

        If IsEndingAtNextRead AndAlso position.HasValue Then
            IsEndingAtNextRead = False
            ReachEnd()
        End If

        Return position
    End Function

#End Region

End Class
