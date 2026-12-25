''' <summary>
''' A producer whose code run by the playback worker throws on demand (the start check, the position update), so a
''' library operation fails after it has changed the playback status.
''' </summary>
Friend Class TestFailingProducer
    Inherits TestPlayerProducer

#Region " Properties "

    ''' <summary>
    ''' Whether the start check and the position update throw.
    ''' </summary>
    Public Property IsFailing As Boolean

#End Region


#Region " Overrides "

    Public Overrides Function CheckCanStart() As Boolean
        If IsFailing Then Throw New InvalidOperationException("Start check failed.")

        Return MyBase.CheckCanStart()
    End Function


    Public Overrides Sub UpdatePlayPosition()
        If IsFailing Then Throw New InvalidOperationException("Position not readable.")

        MyBase.UpdatePlayPosition()
    End Sub

#End Region

End Class
