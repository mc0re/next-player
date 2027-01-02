Imports System.IO
Imports System.Windows
Imports AudioChannelLibrary
Imports AudioPlayerLibrary


''' <summary>
''' An audio player that plays nothing: it only holds the playback info a file sets.
''' </summary>
Friend Class TestAudioPlayer
    Implements IAudioPlayer

#Region " Events "

    Public Event MediaEnded(sender As Object, args As MediaEndedEventArgs) Implements IAudioPlayer.MediaEnded


    Public Event MediaOpened(sender As Object, args As EventArgs) Implements IDurationPlayer.MediaOpened


    Public Event MediaFailed(sender As Object, args As MediaFailedEventArgs) Implements IDurationPlayer.MediaFailed

#End Region


#Region " Properties "

    Public ReadOnly Property Channel As Integer Implements IAudioPlayer.Channel
        Get
            Return 1
        End Get
    End Property


    Public Property Position As TimeSpan Implements IAudioPlayer.Position


    Public Property PlaybackInfo As AudioPlaybackInfo = New AudioPlaybackInfo() Implements IAudioPlayer.PlaybackInfo


    Public ReadOnly Property NaturalDuration As Duration Implements IDurationPlayer.NaturalDuration
        Get
            Return New Duration(TimeSpan.FromSeconds(60))
        End Get
    End Property


    ''' <summary>
    ''' Whether <see cref="Open"/> leaves the file opening until <see cref="CompleteOpen"/>.
    ''' </summary>
    Public Property IsOpenDeferred As Boolean


    ''' <summary>
    ''' The number of calls of <see cref="Execute"/>.
    ''' </summary>
    Public Property ExecuteCount As Integer


    ''' <summary>
    ''' Run once before the action of the next <see cref="Execute"/>, then cleared: something another thread does while
    ''' the player thread is busy.
    ''' </summary>
    Public Property ExecuteHook As Action

#End Region


#Region " IAudioPlayer implementation "

    Public Sub Execute(action As Action) Implements IAudioPlayer.Execute
        ExecuteCount += 1
        Dim hook = ExecuteHook
        ExecuteHook = Nothing
        hook?.Invoke()
        action()
    End Sub


    Public Sub Play() Implements IAudioPlayer.Play
    End Sub


    Public Sub Pause() Implements IAudioPlayer.Pause
    End Sub


    Public Sub [Stop]() Implements IAudioPlayer.Stop
    End Sub

#End Region


#Region " IDurationPlayer implementation "

    ''' <summary>
    ''' Opens at once, as a real player does later on its own thread, unless <see cref="IsOpenDeferred"/>.
    ''' </summary>
    Public Sub Open(fileName As String, channelNo As Integer) Implements IDurationPlayer.Open
        If IsOpenDeferred Then Return

        RaiseEvent MediaOpened(Me, EventArgs.Empty)
    End Sub


    ''' <summary>
    ''' The deferred open finishes.
    ''' </summary>
    Public Sub CompleteOpen()
        RaiseEvent MediaOpened(Me, EventArgs.Empty)
    End Sub


    Public Sub Close() Implements IDurationPlayer.Close
    End Sub


    Public Sub Dispose() Implements IDisposable.Dispose
    End Sub

#End Region


#Region " IVoicePlayer implementation "

    Public Sub PlayAndForget(strm As Stream, channelNo As Integer) Implements Common.IVoicePlayer.PlayAndForget
    End Sub

#End Region

End Class
