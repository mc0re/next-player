Imports PlayerActions


''' <summary>
''' A playlist item that is neither a sound nor an effect, as a text or a PowerPoint action: it has no play position.
''' </summary>
Friend Class TestPlayerCue
    Inherits PlayerAction

#Region " Properties "

    ''' <summary>
    ''' Run while the cue starts, as a slide or a text window holds the UI thread (a tick of the worker meanwhile).
    ''' </summary>
    Public Property StartHook As Action

#End Region


#Region " PlayerAction overrides "

    Public Overrides Sub Start()
        MyBase.Start()
        StartHook?.Invoke()
    End Sub

#End Region

End Class
