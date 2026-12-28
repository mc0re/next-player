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


    ''' <summary>
    ''' Where the last start began on the effect's curve: zero for a start at the beginning.
    ''' </summary>
    Public Property StartedAt As TimeSpan


    Public Overrides Sub PrepareStart()
        MyBase.PrepareStart()
        StartedAt = TimeSpan.Zero
    End Sub


    ''' <summary>
    ''' False: a test effect plays until it is stopped, unless a test says it ends with its targets.
    ''' </summary>
    Public Property EndsWithTargets As Boolean Implements ISoundAutomation.EndsWithTargets


    Public Sub PrepareStartAt(position As TimeSpan) Implements ISoundAutomation.PrepareStartAt
        MyBase.PrepareStart()
        StartedAt = position
    End Sub

End Class
