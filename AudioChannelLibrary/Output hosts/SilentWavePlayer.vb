Imports System.Threading
Imports Common
Imports NAudio.Wave


''' <summary>
''' A player without a device: reads what it plays at the pace of its format and drops it. An output whose device is
''' missing plays through it: its sounds run in time and end, and nothing is heard.
''' </summary>
''' <remarks>
''' Reads on a thread of its own, <see cref="ReadMilliseconds"/> at a time and at most <see cref="LeadMilliseconds"/>
''' ahead of the clock, as a device holds its buffers. <see cref="PlaybackStopped"/> is raised on the synchronization
''' context of the thread that created the player when it has one (a device host's thread), as NAudio's players do.
''' </remarks>
Public NotInheritable Class SilentWavePlayer
    Implements IWavePlayer

#Region " PlaybackStopped event "

    ''' <summary>
    ''' Playback has stopped: by <see cref="[Stop]"/>, or because a read failed (<see cref="StoppedEventArgs.Exception"/>).
    ''' </summary>
    Public Event PlaybackStopped As EventHandler(Of StoppedEventArgs) Implements IWavePlayer.PlaybackStopped

#End Region


#Region " Constants "

    ''' <summary>
    ''' The length of one read (ms).
    ''' </summary>
    Public Const ReadMilliseconds As Integer = 50


    ''' <summary>
    ''' How far the reads may run ahead of the clock (ms): two reads, as a device holds two buffers.
    ''' </summary>
    Public Const LeadMilliseconds As Integer = 2 * ReadMilliseconds


    ''' <summary>
    ''' The longest <see cref="[Stop]"/> waits for a read in progress (ms).
    ''' </summary>
    Private Const StopWaitMilliseconds As Integer = 1000

#End Region


#Region " Fields "

    ''' <summary>
    ''' Guards the state; the reading thread waits on it.
    ''' </summary>
    Private ReadOnly mLock As New Object()


    Private ReadOnly mContext As SynchronizationContext = SynchronizationContext.Current


    Private mProvider As IWaveProvider


    ''' <remarks>Guarded by <see cref="mLock"/>.</remarks>
    Private mState As PlaybackState = PlaybackState.Stopped


    ''' <summary>
    ''' The reading thread; Nothing while none runs.
    ''' </summary>
    ''' <remarks>Guarded by <see cref="mLock"/>.</remarks>
    Private mThread As Thread

#End Region


#Region " Properties "

    ''' <summary>
    ''' Not used: nothing is heard.
    ''' </summary>
    Public Property Volume As Single Implements IWavePlayer.Volume


    Public ReadOnly Property PlaybackState As PlaybackState Implements IWavePlayer.PlaybackState
        Get
            SyncLock mLock
                Return mState
            End SyncLock
        End Get
    End Property


    Public ReadOnly Property OutputWaveFormat As WaveFormat Implements IWavePlayer.OutputWaveFormat
        Get
            Return mProvider?.WaveFormat
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Stop; waits for a read in progress.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        [Stop]()
    End Sub

#End Region


#Region " IWavePlayer implementation "

    Public Sub Init(waveProvider As IWaveProvider) Implements IWavePlayer.Init
        If waveProvider Is Nothing Then Throw New ArgumentNullException(NameOf(waveProvider))

        mProvider = waveProvider
    End Sub


    ''' <summary>
    ''' Start reading, or go on after <see cref="Pause"/> (the clock starts again from there).
    ''' </summary>
    Public Sub Play() Implements IWavePlayer.Play
        If mProvider Is Nothing Then Throw New InvalidOperationException("The player has nothing to play: call Init first.")

        SyncLock mLock
            If mState = PlaybackState.Playing Then Return

            mState = PlaybackState.Playing

            If mThread Is Nothing Then
                mThread = New Thread(AddressOf ReadLoop) With {.Name = "Silent output", .IsBackground = True}
                mThread.Start()
            Else
                Monitor.PulseAll(mLock)
            End If
        End SyncLock
    End Sub


    Public Sub Pause() Implements IWavePlayer.Pause
        SyncLock mLock
            If mState <> PlaybackState.Playing Then Return

            mState = PlaybackState.Paused
            Monitor.PulseAll(mLock)
        End SyncLock
    End Sub


    ''' <summary>
    ''' Stop reading; returns when a read in progress has ended (at most <see cref="StopWaitMilliseconds"/>).
    ''' </summary>
    Public Sub [Stop]() Implements IWavePlayer.Stop
        Dim reader As Thread

        SyncLock mLock
            reader = mThread
            mState = PlaybackState.Stopped
            Monitor.PulseAll(mLock)
        End SyncLock

        If reader IsNot Nothing AndAlso reader IsNot Thread.CurrentThread Then
            reader.Join(StopWaitMilliseconds)
        End If
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Read and drop until stopped; a failing read stops with its exception.
    ''' </summary>
    ''' <remarks>Reading thread.</remarks>
    Private Sub ReadLoop()
        Dim provider = mProvider
        Dim bytesPerSecond = provider.WaveFormat.AverageBytesPerSecond
        Dim buffer = New Byte(provider.WaveFormat.ConvertLatencyToByteSize(ReadMilliseconds) - 1) {}
        Dim clock As New Stopwatch()
        Dim bytesRead = 0L
        Dim failure As Exception = Nothing

        Try
            While WaitForTurn(clock, bytesRead, bytesPerSecond)
                provider.Read(buffer, 0, buffer.Length)
                bytesRead += buffer.Length
            End While

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            failure = ex
        End Try

        SyncLock mLock
            mThread = Nothing
            mState = PlaybackState.Stopped
        End SyncLock

        RaisePlaybackStopped(failure)
    End Sub


    ''' <summary>
    ''' Wait until the next read is due: while paused, and while the reads are <see cref="LeadMilliseconds"/> ahead of
    ''' the clock. A pause starts the clock again.
    ''' </summary>
    ''' <returns>False when stopped</returns>
    ''' <remarks>Reading thread.</remarks>
    Private Function WaitForTurn(clock As Stopwatch, ByRef bytesRead As Long, bytesPerSecond As Integer) As Boolean
        SyncLock mLock
            Do
                Select Case mState
                    Case PlaybackState.Stopped
                        Return False

                    Case PlaybackState.Paused
                        clock.Reset()
                        bytesRead = 0
                        Monitor.Wait(mLock)

                    Case Else
                        If Not clock.IsRunning Then
                            clock.Start()
                        End If

                        Dim aheadMs = bytesRead * 1000 \ bytesPerSecond - clock.ElapsedMilliseconds
                        If aheadMs < LeadMilliseconds Then Return True

                        Monitor.Wait(mLock, CInt(aheadMs - LeadMilliseconds) + 1)
                End Select
            Loop
        End SyncLock
    End Function


    ''' <summary>
    ''' Raise <see cref="PlaybackStopped"/> on the creator's synchronization context, else here.
    ''' </summary>
    ''' <remarks>Reading thread.</remarks>
    Private Sub RaisePlaybackStopped(failure As Exception)
        Dim args As New StoppedEventArgs(failure)

        If mContext Is Nothing Then
            RaiseEvent PlaybackStopped(Me, args)
        Else
            mContext.Post(Sub(state) RaiseEvent PlaybackStopped(Me, args), Nothing)
        End If
    End Sub

#End Region

End Class
