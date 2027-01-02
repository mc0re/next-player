Imports AudioPlayerLibrary


''' <summary>
''' A producer whose code run by the playback worker throws on demand (the start check, the position update), so a
''' library operation fails after it has changed the playback status; its stop throws on demand too.
''' </summary>
Friend Class TestFailingProducer
    Inherits TestPlayerProducer

#Region " Properties "

    ''' <summary>
    ''' Whether the start check and the position update throw.
    ''' </summary>
    Public Property IsFailing As Boolean


    ''' <summary>
    ''' Whether a stop throws (on the UI thread, while the manager applies a batch).
    ''' </summary>
    Public Property IsStopFailing As Boolean


    ''' <summary>
    ''' Whether preparing the start throws (on the UI thread, while the manager applies a batch).
    ''' </summary>
    Public Property IsPrepareFailing As Boolean

#End Region


#Region " Overrides "

    Public Overrides Function CheckCanStart() As StartChecks
        If IsFailing Then Throw New InvalidOperationException("Start check failed.")

        Return MyBase.CheckCanStart()
    End Function


    Public Overrides Function UpdatePlayPosition() As TimeSpan?
        If IsFailing Then Throw New InvalidOperationException("Position not readable.")

        Return MyBase.UpdatePlayPosition()
    End Function


    Public Overrides Sub PrepareStart()
        If IsPrepareFailing Then Throw New InvalidOperationException("Prepare failed.")

        MyBase.PrepareStart()
    End Sub


    Public Overrides Sub [Stop](intendedResume As Boolean)
        If IsStopFailing Then Throw New InvalidOperationException("Stop failed.")

        MyBase.Stop(intendedResume)
    End Sub

#End Region

End Class
