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

End Interface
