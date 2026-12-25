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
    ''' Whether the effect has done its work and ends: the library then takes it out, and it can be triggered again.
    ''' </summary>
    ''' <remarks>
    ''' Asked by the library on its worker thread at every tick, for a parallel effect that plays. Each effect type
    ''' answers for itself: one that outlasts its producers (an echo) answers otherwise than a volume or panning effect.
    ''' </remarks>
    Function IsFinished() As Boolean

End Interface
