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
    ''' Whether a sound producer plays: something is heard (a text or slide cue does not count).
    ''' </summary>
    ReadOnly Property IsSounding As Boolean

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
    ''' The operator sets the action "Next" starts, also one before the current track.
    ''' </summary>
    ''' <remarks>It stays until a main start or the operator changes it; the end of a track does not change it.</remarks>
    Sub SetNextAction(item As IPlayerAction)


    ''' <summary>
    ''' Request stopping the given parallel action.
    ''' </summary>
    Sub StopSingle(item As IPlayerAction)


    ''' <summary>
    ''' The operator's pause: the main line, the parallels, their effects and the running texts pause where they are.
    ''' </summary>
    Sub PauseAll()


    ''' <summary>
    ''' Resume everything the operator's pause has paused.
    ''' </summary>
    Sub ResumeAll()

#End Region

End Interface
