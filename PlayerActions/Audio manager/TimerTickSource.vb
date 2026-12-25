Imports System.Timers


''' <summary>
''' Ticks with a <see cref="Timer"/>: the elapsed events come on pool threads. The time is measured with a
''' <see cref="Stopwatch"/>.
''' </summary>
Public NotInheritable Class TimerTickSource
    Implements ITickSource

#Region " Tick event "

    ''' <inheritdoc/>
    ''' <remarks>
    ''' Raised on a pool thread while Start, Stop and Dispose wait: a handler must not wait for a thread that calls them.
    ''' </remarks>
    Public Event Tick() Implements ITickSource.Tick

#End Region


#Region " Fields "

    Private ReadOnly mLock As New Object()


    Private ReadOnly mStopwatch As Stopwatch = Stopwatch.StartNew()


    Private WithEvents mTimer As Timer


    Private mIsDisposed As Boolean

#End Region


#Region " Properties "

    ''' <inheritdoc/>
    Public ReadOnly Property Interval As Double Implements ITickSource.Interval


    ''' <inheritdoc/>
    Public ReadOnly Property Time As Double Implements ITickSource.Time
        Get
            Return mStopwatch.Elapsed.TotalMilliseconds
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <param name="interval">The time between two ticks [ms]</param>
    Public Sub New(interval As Double)
        Me.Interval = interval
        mTimer = New Timer(interval)
    End Sub


    ''' <summary>
    ''' Stop the timer for good; <see cref="Start"/> does nothing afterwards.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        SyncLock mLock
            If mIsDisposed Then Return

            mIsDisposed = True
            mTimer.Dispose()
        End SyncLock
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' Raise <see cref="Tick"/>, unless the timer was stopped while this event was on its way.
    ''' </summary>
    Private Sub ElapsedHandler(sender As Object, args As ElapsedEventArgs) Handles mTimer.Elapsed
        SyncLock mLock
            If mIsDisposed OrElse Not mTimer.Enabled Then Return

            RaiseEvent Tick()
        End SyncLock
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
