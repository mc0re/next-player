Imports Common


Public Interface IPlayerAction
    Inherits IPlaylistAction, IDurationElement

#Region " Essential properties "

    ''' <summary>
    ''' Whether an action can be executed by calling Start.
    ''' E.g. comments can not.
    ''' </summary>
    Property CanExecute As Boolean


    ''' <summary>
    ''' True when the action is enabled.
    ''' </summary>
    Property IsEnabled As Boolean


    ''' <summary>
    ''' Current position in playback / automation.
    ''' </summary>
    Property PlayPosition As TimeSpan


    ''' <summary>
    ''' At which PlayPosition the playback started.
    ''' Usually 0, unless the playback is cut.
    ''' </summary>
    ReadOnly Property StartPosition As TimeSpan


    ''' <summary>
    ''' At which PlayPosition the playback stops, offset from the end.
    ''' Usually 0, unless the playback is cut.
    ''' </summary>
    ReadOnly Property StopPosition As TimeSpan


    ''' <summary>
    ''' Whether to stop the previous sound.
    ''' </summary>
    Property ExecutionType As ExecutionTypes


    ''' <summary>
    ''' How the action's execution is related to the previous actions.
    ''' </summary>
    Property DelayType As DelayTypes


    ''' <summary>
    ''' Where to measure the delay from.
    ''' </summary>
    Property DelayReference As DelayReferences


    ''' <summary>
    ''' Value used if <see cref="DelayType"/> requires one, or for cross-fade.
    ''' </summary>
    Property DelayBefore As TimeSpan

#End Region


#Region " Assistive properties, only used during playback "

    ''' <summary>
    ''' Action's index in the playlist (1..).
    ''' </summary>
    Property Index As Integer


    ''' <summary>
    ''' Whether the action is "global parallel".
    ''' </summary>
    ''' <returns></returns>
    Property IsGlobalParallel As Boolean


    ''' <summary>
    ''' The actual reference action, described in <see cref="DelayReference"/>.
    ''' Calculated upon structure change by <see cref="PlaylistStructureLibrary.ArrangeStructure"/>.
    ''' </summary>
    Property ReferenceAction As IPlayerAction


    ''' <summary>
    ''' Whether the action is out of play because it refers to a disabled track, or to a row out of play for that: it is
    ''' handled as a disabled action, its own <see cref="IsEnabled"/> unchanged.
    ''' Calculated upon structure change by <see cref="PlaylistStructureLibrary.ArrangeStructure"/>.
    ''' </summary>
    Property IsDisabledByReference As Boolean


    ''' <summary>
    ''' Whether the action has been modified.
    ''' The flag is regulated by PlayerActionCollection.
    ''' </summary>
    Property IsSaveNeeded As Boolean


    ''' <summary>
    ''' True when playback or pause. UI-only.
    ''' </summary>
    Property IsActive As Boolean


    ''' <summary>
    ''' True when the playback is ongoing.
    ''' </summary>
    Property IsPlaying As Boolean


    ''' <summary>
    ''' Whether this action is a parallel to the currently executing main action.
    ''' </summary>
    Property IsActiveParallel As Boolean


    ''' <summary>
    ''' If this is a parallel action, this property identifies its parent.
    ''' </summary>
    Property ParallelParent As IPlayerAction


    ''' <summary>
    ''' If this is a parallel action, this property is its number in the list (1..).
    ''' </summary>
    Property ParallelIndex As Integer


    ''' <summary>
    ''' Whether the parallel index is applicable (shown in UI).
    ''' </summary>
    Property HasParallelIndex As Boolean


    ''' <summary>
    ''' A list of parallel actions, to which this one is a parent.
    ''' </summary>
    Property Parallels As IList(Of IPlayerAction)


    ''' <summary>
    ''' Whether this action is the next one after the currently playing one.
    ''' </summary>
    Property IsNext As Boolean


    ''' <summary>
    ''' Next action in after this one.
    ''' </summary>
    Property NextAction As IPlayerAction


    ''' <summary>
    ''' When was the action started, in playlist time.
    ''' </summary>
    ''' <remarks>
    ''' For a start from the "play from here" mark: when its start position would have been played, that is,
    ''' earlier by the skipped part.
    ''' </remarks>
    Property StartTime As Double

#End Region


#Region " Methods "

    ''' <summary>
    ''' Prepare before the Start (when starting, not resuming).
    ''' </summary>
    Sub PrepareStart()


    ''' <summary>
    ''' Used to update the playback position from inside the action.
    ''' </summary>
    ''' <returns>
    ''' The play position as the playback has it now (also paused); Nothing when nothing plays it (not started, ended,
    ''' stopped)
    ''' </returns>
    ''' <remarks>Runs on the playback worker in every tick; the library follows the value it returns.</remarks>
    Function UpdatePlayPosition() As TimeSpan?

#End Region

End Interface
