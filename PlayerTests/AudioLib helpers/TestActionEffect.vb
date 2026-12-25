Imports AudioPlayerLibrary


Friend Class TestActionEffect
    Inherits TestAction
    Implements ISoundAutomation

    Public Property EffectTargetMain As EffectTargets Implements ISoundAutomation.EffectTargetMain

    Public Property EffectTargetParallel As EffectTargets Implements ISoundAutomation.EffectTargetParallel

    Private mTargetList As IList(Of ISoundProducer) = New List(Of ISoundProducer)()

    Public Property TargetList As IList(Of ISoundProducer) Implements ISoundAutomation.TargetList
        Get
            CheckThread(NameOf(TargetList))
            Return mTargetList
        End Get
        Set(value As IList(Of ISoundProducer))
            mTargetList = value
        End Set
    End Property

    Public Sub PrepareStartAt(position As TimeSpan) Implements ISoundAutomation.PrepareStartAt
        PrepareStart()
    End Sub

    Public Function IsFinished() As Boolean Implements ISoundAutomation.IsFinished
        Return False
    End Function

End Class
