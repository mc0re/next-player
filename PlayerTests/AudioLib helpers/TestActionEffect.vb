Imports AudioPlayerLibrary


Friend Class TestActionEffect
    Inherits TestAction
    Implements ISoundAutomation

    Public Property EffectTargetMain As EffectTargets Implements ISoundAutomation.EffectTargetMain

    Public Property EffectTargetParallel As EffectTargets Implements ISoundAutomation.EffectTargetParallel

    Public Property TargetList As IList(Of ISoundProducer) = New List(Of ISoundProducer)() Implements ISoundAutomation.TargetList

    Public Sub PrepareStartAt(position As TimeSpan) Implements ISoundAutomation.PrepareStartAt
        PrepareStart()
    End Sub

    Public Function IsFinished() As Boolean Implements ISoundAutomation.IsFinished
        Return False
    End Function

End Class
