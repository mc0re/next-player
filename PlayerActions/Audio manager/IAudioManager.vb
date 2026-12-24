Imports AudioPlayerLibrary


''' <summary>
''' API for controlling the playback of the playlist actions.
''' </summary>
Public Interface IAudioManager

#Region " Playback events "

    ''' <summary>
    ''' The given action has started playback.
    ''' </summary>
    Event PlaybackStarted(sender As IAudioManager, action As IPlayerAction)


    ''' <summary>
    ''' The given action has stopped or paused playback.
    ''' </summary>
    Event PlaybackEnded(sender As IAudioManager, action As IPlayerAction)


    ''' <summary>
    ''' Playlist state is changed - such as what is currently playing and what's next.
    ''' </summary>
    Event StateChanged(sender As IAudioManager, state As PlaylistState)


    ''' <summary>
    ''' Playlist time is changed.
    ''' </summary>
    Event PlaybackTimeChanged(sender As IAudioManager, time As TimeSpan)

#End Region


#Region " Properties "

    ReadOnly Property IsPlaying As Boolean

    ReadOnly Property IsActive As Boolean

    ReadOnly Property IsManuallyPaused As Boolean


    ''' <summary>
    ''' Whether an action waits for its trigger: a delay, a clock time or the end of another action.
    ''' </summary>
    ReadOnly Property HasPendingTriggers As Boolean


    ''' <summary>
    ''' Whether a sound or an effect is being started: <see cref="IsPlaying"/> follows on the next tick.
    ''' </summary>
    ReadOnly Property IsStarting As Boolean

#End Region


#Region " Structure API "

    Sub SetPlaylist(value As PlayerActionCollection)

#End Region


#Region " Playback API "

    ''' <summary>
    ''' Reset the list state.
    ''' </summary>
    Sub Reset()


    ''' <summary>
    ''' Start the playlist without actually playing anything at the moment.
    ''' </summary>
    Sub StartWaiting()


    ''' <summary>
    ''' Request playing the given action on the timeline defined by the item.
    ''' </summary>
    ''' <param name="command">The operator's command; it decides whether the "play from here" mark is used</param>
    Sub Play(item As IPlayerAction, interrupt As ExecutionTypes, command As ManualStarts)


    ''' <summary>
    ''' Request stopping and replaying the given action on the timeline defined by the item.
    ''' </summary>
    ''' <param name="command">The operator's command; it decides whether the "play from here" mark is used</param>
    Sub Restart(item As IPlayerAction, interrupt As ExecutionTypes, command As ManualStarts)


    ''' <summary>
    ''' Request stopping the given parallel action.
    ''' </summary>
    Sub StopSingle(item As IPlayerAction)


    ''' <summary>
    ''' Pause all playback (stops the parallel timelines).
    ''' </summary>
    Sub PauseAll()


    ''' <summary>
    ''' Resume playback on the main timeline.
    ''' </summary>
    Sub ResumeMain()

#End Region

End Interface
