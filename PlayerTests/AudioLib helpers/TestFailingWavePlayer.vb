Imports NAudio.Wave


''' <summary>
''' A device player that fails on demand and, like WASAPI and ASIO outputs, accepts one Init only.
''' </summary>
''' <remarks>Plays nothing: Play only marks it playing.</remarks>
Friend Class TestFailingWavePlayer
    Implements IWavePlayer

#Region " Events "

    Public Event PlaybackStopped As EventHandler(Of StoppedEventArgs) Implements IWavePlayer.PlaybackStopped

#End Region


#Region " Properties "

    Public Property ThrowOnInit As Boolean


    Public Property ThrowOnPlay As Boolean


    Public Property ThrowOnStop As Boolean


    Public Property InitCount As Integer


    Public Property IsPlaying As Boolean


    Public Property IsStopped As Boolean


    Public Property IsDisposed As Boolean


    ''' <summary>
    ''' What the player was given to play: a test reads from it what the device would get.
    ''' </summary>
    Public Property Provider As IWaveProvider

#End Region


#Region " IWavePlayer properties "

    Public Property Volume As Single Implements IWavePlayer.Volume


    Public ReadOnly Property PlaybackState As PlaybackState Implements IWavePlayer.PlaybackState
        Get
            Return If(IsPlaying, PlaybackState.Playing, PlaybackState.Stopped)
        End Get
    End Property


    Public ReadOnly Property OutputWaveFormat As WaveFormat Implements IWavePlayer.OutputWaveFormat
        Get
            Return New WaveFormat()
        End Get
    End Property

#End Region


#Region " IWavePlayer API "

    Public Sub Init(waveProvider As IWaveProvider) Implements IWavePlayer.Init
        InitCount += 1
        If InitCount > 1 Then Throw New InvalidOperationException("Init called a second time.")
        If ThrowOnInit Then Throw New InvalidOperationException("Device error in Init.")

        Provider = waveProvider
    End Sub


    Public Sub Play() Implements IWavePlayer.Play
        If ThrowOnPlay Then Throw New InvalidOperationException("Device error in Play.")

        IsPlaying = True
    End Sub


    Public Sub [Stop]() Implements IWavePlayer.Stop
        If ThrowOnStop Then Throw New InvalidOperationException("Device error in Stop.")

        IsPlaying = False
        IsStopped = True
        RaiseEvent PlaybackStopped(Me, New StoppedEventArgs())
    End Sub


    Public Sub Pause() Implements IWavePlayer.Pause
        IsPlaying = False
    End Sub


    ''' <summary>
    ''' Stop with an error, as a device does when it is unplugged.
    ''' </summary>
    Public Sub Fail(ex As Exception)
        IsPlaying = False
        RaiseEvent PlaybackStopped(Me, New StoppedEventArgs(ex))
    End Sub


    Public Sub Dispose() Implements IDisposable.Dispose
        IsDisposed = True
    End Sub

#End Region

End Class
