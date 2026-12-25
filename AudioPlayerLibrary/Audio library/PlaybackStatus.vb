Imports Common

Public Class PlaybackStatus

#Region " Fields "

    Private ReadOnly mTimeService As ITimeService


    ''' <summary>
    ''' The wall time each action set for a time of day fires at in this run, with the time it was worked out for.
    ''' </summary>
    Private ReadOnly mTimesOfDay As New Dictionary(Of IPlayerAction, Tuple(Of TimeSpan, Double))()


    ''' <summary>
    ''' Gives the values of an action the library works with.
    ''' </summary>
    Private ReadOnly mValuesOf As Func(Of IPlayerAction, ActionValues)

#End Region


#Region " Simple properties "

    ''' <summary>
    ''' Whether any sound is being played or expected to be played (on pause or awaiting a trigger).
    ''' </summary>
    Public Property IsActive As Boolean


    ''' <summary>
    ''' Whether any action is being played.
    ''' </summary>
    Public Property IsPlaying As Boolean


    ''' <summary>
    ''' Whether a sound producer plays: something is heard. A text or slide cue that stays playing does not count.
    ''' </summary>
    Public Property IsSounding As Boolean


    ''' <summary>
    ''' Whether the playback is temporarily stalled.
    ''' </summary>
    Public Property IsManuallyPaused As Boolean


    ''' <summary>
    ''' Time since the the playback has been started [milliseconds].
    ''' If he playback is paused, keeps its value.
    ''' </summary>
    Public Property PlaylistTime As Double


    ''' <summary>
    ''' Last (possibly active) producer on the main line.
    ''' Used for replay.
    ''' </summary>
    Public Property LastMainProducer As ISoundProducer


    ''' <summary>
    ''' Action to start on the Next command.
    ''' </summary>
    Public Property NextAction As IPlayerAction


    ''' <summary>
    ''' Starts with the timer, so StartTime is 00:00.
    ''' </summary>
    Public ReadOnly ActiveTimeAnchor As New TriggerReference(False)


    ''' <summary>
    ''' Follows the real time, so StartTime is Now.
    ''' </summary>
    Public ReadOnly WallTimeAnchor As New TriggerReference(True)

#End Region


#Region " ActiveParallels property "

    Private mActiveParallels As IList(Of IPlayerAction) = New List(Of IPlayerAction)


    ''' <summary>
    ''' A list of active parallel actions.
    ''' </summary>
    Public Property ActiveParallels As IList(Of IPlayerAction)
        Get
            Return mActiveParallels
        End Get
        Set(value As IList(Of IPlayerAction))
            mActiveParallels = If(value, New List(Of IPlayerAction))
        End Set
    End Property

#End Region


#Region " ActiveMainProducer read-only property "

    Private mActiveMainProducer As ISoundProducer


    ''' <summary>
    ''' Last started and still running main-line producer action.
    ''' </summary>
    Public Property ActiveMainProducer As ISoundProducer
        Get
            Return mActiveMainProducer
        End Get
        Private Set(value As ISoundProducer)
            mActiveMainProducer = value
        End Set
    End Property

#End Region


#Region " ActiveMainAction read-only property "

    Private mActiveMainAction As IPlayerAction


    ''' <summary>
    ''' Last started and still running main-line action (producer or automation).
    ''' </summary>
    Public Property ActiveMainAction As IPlayerAction
        Get
            Return mActiveMainAction
        End Get
        Private Set(value As IPlayerAction)
            mActiveMainAction = value
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' A status that reads the values of the actions from the actions themselves, on the calling thread.
    ''' </summary>
    Public Sub New()
        Me.New(AddressOf ActionValues.Take)
    End Sub


    ''' <summary>
    ''' A status that reads the values of the actions through the given resolver.
    ''' </summary>
    Friend Sub New(valuesOf As Func(Of IPlayerAction, ActionValues))
        mTimeService = InterfaceMapper.GetImplementation(Of ITimeService)()
        mValuesOf = valuesOf
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Reset the whole playback
    ''' </summary>
    Public Sub Reset()
        IsActive = False
        IsPlaying = False
        IsSounding = False
        IsManuallyPaused = False

        ActiveMainProducer = Nothing
        ActiveMainAction = Nothing
        LastMainProducer = Nothing
        NextAction = Nothing
        ActiveParallels.Clear()

        PlaylistTime = 0
        ActiveTimeAnchor.ResetAnchor()
        ActiveTimeAnchor.SetTimeAnchor(0)
        mTimesOfDay.Clear()

        ' Wall time starts at midnight
        WallTimeAnchor.ResetAnchor()
        Dim curMs = mTimeService.GetCurrentTime()
        Dim dayStart = mTimeService.GetTime(mTimeService.ToDateTime(curMs).Date)
        WallTimeAnchor.SetTimeAnchor(dayStart)
    End Sub


    ''' <summary>
    ''' Set a new active main line producer.
    ''' </summary>
    Public Sub SetMainProducer(producer As ISoundProducer)
        If producer IsNot Nothing AndAlso Not producer.Equals(ActiveMainAction) Then
            LastMainProducer = producer
        End If

        ActiveMainProducer = producer

        If producer IsNot Nothing Then
            NextAction = mValuesOf(producer).NextAction
        End If

        SetMainAction(producer, False)
    End Sub


    ''' <summary>
    ''' Set a new active main line action.
    ''' </summary>
    ''' <param name="overwrite">When true, overwrites the data; when False, only writes the data if was empty</param>
    Public Sub SetMainAction(act As IPlayerAction, overwrite As Boolean)
        If overwrite OrElse ActiveMainAction Is Nothing Then
            ActiveMainAction = act

            If act IsNot Nothing Then
                NextAction = mValuesOf(act).NextAction
            End If
        End If
    End Sub


    ''' <summary>
    ''' The wall time at which an action set for a time of day (its delay since midnight) fires in this run: the next
    ''' time the wall clock shows that time, counted from the first time it is asked in the run.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the playback worker. A time that has just passed means tomorrow. The answer stays for the run, so
    ''' triggers set again (an edit, a pause, a stop-all start) neither move it nor arm a fired action for the next
    ''' day; a new run (reset) or a changed time works it out again from now. Local wall time: the time service counts
    ''' the local clock, so a daylight-saving change moves the clock, not the target.
    ''' </remarks>
    Public Function GetTimeOfDay(act As IPlayerAction) As Double
        Dim delay = mValuesOf(act).DelayBefore
        Dim known As Tuple(Of TimeSpan, Double) = Nothing
        If mTimesOfDay.TryGetValue(act, known) AndAlso known.Item1 = delay Then Return known.Item2

        Dim now = mTimeService.GetCurrentTime()
        Dim today = mTimeService.ToDateTime(now).Date
        Dim target = mTimeService.GetTime(today + delay)

        If target < now Then
            target = mTimeService.GetTime(today.AddDays(1) + delay)
        End If

        mTimesOfDay(act) = Tuple.Create(delay, target)

        Return target
    End Function


    ''' <summary>
    ''' Drop the active and last main actions and producers that refer to an action no longer in the playlist.
    ''' </summary>
    Public Sub ForgetAction(act As IPlayerAction)
        If ActiveMainProducer Is act Then
            ActiveMainProducer = Nothing
        End If

        If ActiveMainAction Is act Then
            ActiveMainAction = Nothing
        End If

        If LastMainProducer Is act Then
            LastMainProducer = Nothing
        End If
    End Sub

#End Region

End Class
