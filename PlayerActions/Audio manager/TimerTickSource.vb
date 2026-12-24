Imports System.Timers


''' <summary>
''' Ticks with a <see cref="Timer"/>: the elapsed events come on pool threads.
''' </summary>
Public NotInheritable Class TimerTickSource
    Implements ITickSource

#Region " Tick event "

    Public Event Tick() Implements ITickSource.Tick

#End Region


#Region " Fields "

    Private ReadOnly mLock As New Object()


    Private WithEvents mTimer As Timer


    Private mIsDisposed As Boolean

#End Region


#Region " Properties "

    Public ReadOnly Property Interval As Double Implements ITickSource.Interval

#End Region


#Region " Init and clean-up "

    ''' <param name="interval">The time between two ticks [ms]</param>
    Public Sub New(interval As Double)
        Me.Interval = interval
        mTimer = New Timer(interval)
    End Sub


    Public Sub Dispose() Implements IDisposable.Dispose
        SyncLock mLock
            If mIsDisposed Then Return

            mIsDisposed = True
            mTimer.Dispose()
        End SyncLock
    End Sub

#End Region


#Region " Event listeners "

    Private Sub ElapsedHandler(sender As Object, args As ElapsedEventArgs) Handles mTimer.Elapsed
        RaiseEvent Tick()
    End Sub

#End Region


#Region " ITickSource implementation "

    Public Sub Start() Implements ITickSource.Start
        SyncLock mLock
            If mIsDisposed OrElse mTimer.Enabled Then Return

            mTimer.Start()
        End SyncLock
    End Sub


    Public Sub [Stop]() Implements ITickSource.Stop
        SyncLock mLock
            If mIsDisposed OrElse Not mTimer.Enabled Then Return

            mTimer.Stop()
        End SyncLock
    End Sub

#End Region

End Class
