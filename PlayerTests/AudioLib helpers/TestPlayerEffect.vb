Imports AudioPlayerLibrary
Imports PlayerActions


''' <summary>
''' A playlist item that is an automation and changes nothing.
''' </summary>
Friend Class TestPlayerEffect
    Inherits PlayerAction
    Implements ISoundAutomation

    Public Property EffectTargetMain As EffectTargets Implements ISoundAutomation.EffectTargetMain


    Public Property EffectTargetParallel As EffectTargets Implements ISoundAutomation.EffectTargetParallel


    Public Property TargetList As IList(Of ISoundProducer) = New List(Of ISoundProducer)() Implements ISoundAutomation.TargetList

End Class
