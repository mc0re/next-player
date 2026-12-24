''' <summary>
''' A producer whose start position throws on demand, so a library operation fails after it has changed the
''' playback status.
''' </summary>
Friend Class TestFailingProducer
    Inherits TestPlayerProducer

#Region " Properties "

    ''' <summary>
    ''' Whether reading the start position throws.
    ''' </summary>
    Public Property IsFailing As Boolean

#End Region


#Region " PlayerAction overrides "

    Public Overrides ReadOnly Property StartPositionReadOnly As TimeSpan
        Get
            If IsFailing Then Throw New InvalidOperationException("Start position not readable.")

            Return MyBase.StartPositionReadOnly
        End Get
    End Property

#End Region

End Class
