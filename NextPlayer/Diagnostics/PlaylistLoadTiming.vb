Imports System.Windows.Threading
Imports Common
Imports Serilog


''' <summary>
''' Logs how long a playlist load takes: until its rows are shown, the window is idle for the first time, the commands
''' are enabled, its waveforms are computed and the background work on its files (waveforms, durations, true peaks,
''' format probes) has ended. Each moment is one line "Playlist load: ... after N ms", counted from the start of the
''' load.
''' </summary>
''' <remarks>UI thread. A load that failed logs nothing after its start.</remarks>
Public NotInheritable Class PlaylistLoadTiming

#Region " Constants "

    ''' <summary>
    ''' How long the background work is watched before the watch gives up [ms].
    ''' </summary>
    Private Const GiveUpAfter = 600000

#End Region


#Region " Fields "

    Private ReadOnly mLogger As ILogger


    Private ReadOnly mDispatcher As Dispatcher


    ''' <summary>
    ''' Whether durations are being measured.
    ''' </summary>
    Private ReadOnly mIsDurationBusy As Func(Of Boolean)


    ''' <summary>
    ''' Runs from the start of the last load; Nothing before the first one.
    ''' </summary>
    Private mWatch As Stopwatch


    ''' <summary>
    ''' The number of the load: a post of an earlier load logs nothing.
    ''' </summary>
    Private mLoadNumber As Integer


    ''' <summary>
    ''' Whether the load has set its rows and the enabled commands are not logged yet.
    ''' </summary>
    Private mIsCommandsPending As Boolean


    Private mIsWaveformsLogged As Boolean


    ''' <summary>
    ''' Looks at the background work of the load until it has ended.
    ''' </summary>
    Private WithEvents mPollTimer As DispatcherTimer

#End Region


#Region " Init and clean-up "

    ''' <param name="isDurationBusy">Whether durations are being measured</param>
    Public Sub New(logger As ILogger, dispatcher As Dispatcher, isDurationBusy As Func(Of Boolean))
        mLogger = logger
        mDispatcher = dispatcher
        mIsDurationBusy = isDurationBusy
        mPollTimer = New DispatcherTimer(DispatcherPriority.Normal, dispatcher) With {
            .Interval = TimeSpan.FromMilliseconds(100)
        }
    End Sub

#End Region


#Region " Event listeners "

    Private Sub PollTimerTickHandler() Handles mPollTimer.Tick
        If Not mIsWaveformsLogged AndAlso WaveformStorage.PendingCount = 0 Then
            mIsWaveformsLogged = True
            LogMoment("waveforms done")
        End If

        If mIsWaveformsLogged AndAlso BackgroundWork.PendingCount = 0 AndAlso Not mIsDurationBusy() Then
            mPollTimer.Stop()
            LogMoment("background work done")
        ElseIf mWatch.ElapsedMilliseconds > GiveUpAfter Then
            mPollTimer.Stop()
            LogMoment("background work still running")
        End If
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' A load begins: the time counts from now, the waveform requests from zero.
    ''' </summary>
    Public Sub Begin()
        mLoadNumber += 1
        mWatch = Stopwatch.StartNew()
        mIsCommandsPending = False
        mIsWaveformsLogged = False
        mPollTimer.Stop()
        WaveformStorage.ResetRequestStatistics()
    End Sub


    ''' <summary>
    ''' The playlist is read and set: log when its rows are shown (the window takes input again) and when the window is
    ''' idle for the first time, then watch the background work.
    ''' </summary>
    Public Sub Shown()
        Dim load = mLoadNumber
        mIsCommandsPending = True

        mDispatcher.BeginInvoke(
            DispatcherPriority.Input,
            New Action(
                Sub()
                    If load <> mLoadNumber Then Return

                    LogMoment("rows shown")
                    mPollTimer.Start()
                End Sub))

        mDispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            New Action(
                Sub()
                    If load = mLoadNumber Then LogMoment("UI idle")
                End Sub))
    End Sub


    ''' <summary>
    ''' The commands are enabled again after the load.
    ''' </summary>
    Public Sub CommandsEnabled()
        If Not mIsCommandsPending Then Return

        mIsCommandsPending = False
        LogMoment("commands enabled")
    End Sub

#End Region


#Region " Utility "

    Private Sub LogMoment(moment As String)
        Dim stats = WaveformStorage.GetRequestStatistics()

        mLogger.Information(
            "Playlist load: {Moment:l} after {Elapsed} ms; {Requests} waveform requests took {RequestTime:0} ms on the UI thread, {Computed} waveforms computed.",
            moment, mWatch.ElapsedMilliseconds, stats.Requests, stats.Milliseconds, stats.Computed)
    End Sub

#End Region

End Class
