Public Interface ISoundAutomation
    Inherits IPlayerAction

    Property EffectTargetMain As EffectTargets


    Property EffectTargetParallel As EffectTargets


    Property TargetList As IList(Of ISoundProducer)


    ''' <summary>
    ''' Prepare a start at the given position of the effect, as if it had run that long already.
    ''' </summary>
    ''' <remarks>Runs on the UI thread, instead of <see cref="IPlayerAction.PrepareStart"/>.</remarks>
    Sub PrepareStartAt(position As TimeSpan)


    ''' <summary>
    ''' Whether the effect ends once none of its targets plays or is paused: the library then takes it out, and it can
    ''' be triggered again. False for an effect that outlasts its producers (an echo, none yet).
    ''' </summary>
    ''' <remarks>
    ''' Read by the library on its worker thread; when the targets have stopped it decides from its own record, not
    ''' from the items. Never changes for an effect.
    ''' </remarks>
    ReadOnly Property EndsWithTargets As Boolean

End Interface
