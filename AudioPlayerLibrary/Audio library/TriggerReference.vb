''' <summary>
''' Used for anchoring automatic delays.
''' </summary>
''' <remarks>
''' For an action the end time comes from a base: a playlist time and the play position the action had then.
''' The base is the start (time and start position) until <see cref="CalculateEndTime"/> moves it after a seek;
''' the start time then moves along, so it stays the playlist time at which the start position was (or would have
''' been) played.
''' </remarks>
Public NotInheritable Class TriggerReference

#Region " Fields "

    ''' <summary>
    ''' The playlist time of the base [ms].
    ''' </summary>
    Private mBaseTime As Double


    ''' <summary>
    ''' The play position of the action at <see cref="mBaseTime"/>.
    ''' </summary>
    Private mBasePosition As TimeSpan


    ''' <summary>
    ''' The values of the action the end is worked out from: its duration, start and stop position.
    ''' </summary>
    Private mValues As ActionValues

#End Region


#Region " State property "

    Private mState As AnchorStates


    ''' <summary>
    ''' What became of the action; a clock anchor is always <see cref="AnchorStates.Running"/>.
    ''' </summary>
    Public Property State As AnchorStates
        Get
            Return mState
        End Get
        Friend Set(value As AnchorStates)
            mState = value
        End Set
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether the time refers to wall clock or playlist clock.
    ''' The playlist can be paused, the wall clock cannot.
    ''' </summary>
    Public ReadOnly Property IsAbsolute As Boolean


    ''' <summary>
    ''' Whether the action was started.
    ''' </summary>
    Public ReadOnly Property IsStarted As Boolean


    ''' <summary>
    ''' When the action was started.
    ''' </summary>
    Public ReadOnly Property StartTime As Double


    ''' <summary>
    ''' Whether the duration is set.
    ''' </summary>
    Public ReadOnly Property HasDuration As Boolean


    ''' <summary>
    ''' When the action will end.
    ''' Only valid if <see cref="HasDuration"/> is true.
    ''' </summary>
    Public ReadOnly Property EndTime As Double


    ''' <summary>
    ''' THe actual action behind the reference.
    ''' </summary>
    Public ReadOnly Property Action As IPlayerAction

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Convenience constructor.
    ''' </summary>
    ''' <param name="isAbsolute">True if the anchor refers to absolute time, False - if playlist time</param>
    Public Sub New(isAbsolute As Boolean)
        Me.IsAbsolute = isAbsolute
    End Sub


    ''' <summary>
    ''' Convenience constructor.
    ''' </summary>
    ''' <param name="act">
    ''' There is a number of checks before this method is called.
    ''' So we assume the given action is correctly identified, and thus is about to start.
    ''' </param>
    ''' <remarks>
    ''' Reads the action's values and <see cref="IPlayerAction.StartTime"/> now: for a caller on the thread that owns
    ''' the action. The play position is not read: it is set later, on the UI thread.
    ''' </remarks>
    Public Sub New(act As IPlayerAction)
        Me.New(ActionValues.Take(act), act.StartTime)
    End Sub


    ''' <summary>
    ''' The anchor of an action started at the given time.
    ''' </summary>
    ''' <param name="startTime">
    ''' The playlist time at which its start position was (or would have been) played [ms]
    ''' </param>
    ''' <remarks>The play position is not read: it is set later, on the UI thread.</remarks>
    Friend Sub New(values As ActionValues, startTime As Double)
        IsAbsolute = False
        IsStarted = True
        Me.StartTime = startTime
        Action = values.Action
        mValues = values
        mBaseTime = startTime
        mBasePosition = values.StartPosition
        UpdateEndTime()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Setup this trigger for the given action.
    ''' </summary>
    Public Sub SetTimeAnchor(currentTime As Double)
        _StartTime = currentTime
        _IsStarted = True
        _HasDuration = False
    End Sub


    ''' <summary>
    ''' Move the base to the current play position: the end is now plus what is left to play, the start is now
    ''' minus what has been played since the start position.
    ''' </summary>
    ''' <param name="currentTime">Current, usually playlist, time</param>
    ''' <remarks>Reads the action's play position now: for a caller on the thread that owns the action.</remarks>
    Public Sub CalculateEndTime(currentTime As Double)
        If Action Is Nothing Then
            mBaseTime = currentTime
            UpdateEndTime()
        Else
            CalculateEndTime(currentTime, Action.PlayPosition)
        End If
    End Sub


    ''' <summary>
    ''' Move the base to the given play position: the end is now plus what is left to play, the start is now minus
    ''' what has been played since the start position.
    ''' </summary>
    ''' <param name="currentTime">Current, usually playlist, time</param>
    ''' <param name="position">The play position of the action at <paramref name="currentTime"/></param>
    Friend Sub CalculateEndTime(currentTime As Double, position As TimeSpan)
        mBaseTime = currentTime
        mBasePosition = position
        _StartTime = currentTime - (mBasePosition - mValues.StartPosition).TotalMilliseconds
        UpdateEndTime()
    End Sub


    ''' <summary>
    ''' Calculate anchor's end time again from the action's duration and stop position, keeping the base.
    ''' </summary>
    Public Sub UpdateEndTime()
        If mValues IsNot Nothing AndAlso mValues.HasDuration Then
            Dim leftToPlay = mValues.Duration.TotalMilliseconds -
                             mValues.StopPosition.TotalMilliseconds -
                             mBasePosition.TotalMilliseconds

            _EndTime = mBaseTime + leftToPlay
            _HasDuration = True
        Else
            _HasDuration = False
        End If
    End Sub


    ''' <summary>
    ''' The action's values have changed (an edit, a duration known after the load): the end is worked out from these
    ''' at the next <see cref="UpdateEndTime"/>.
    ''' </summary>
    Friend Sub SetValues(values As ActionValues)
        mValues = values
    End Sub


    ''' <summary>
    ''' The action ended at the given time, before its predicted end: that is its end from now on.
    ''' </summary>
    ''' <param name="endTime">Playlist time [ms]</param>
    Friend Sub EndAt(endTime As Double)
        _EndTime = endTime
        _HasDuration = True
    End Sub


    ''' <summary>
    ''' Reset this trigger.
    ''' </summary>
    Public Sub ResetAnchor()
        _StartTime = 0
        _IsStarted = False
        _HasDuration = False
    End Sub

#End Region

End Class
