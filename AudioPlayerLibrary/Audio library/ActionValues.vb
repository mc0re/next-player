''' <summary>
''' The values of one item that the playback library works with, copied on the thread that owns the item.
''' </summary>
''' <remarks>
''' Never changed once taken: the library's worker reads these, not the item's properties, which the UI thread edits
''' and the structure rearranges.
''' </remarks>
Public NotInheritable Class ActionValues

#Region " Properties "

    ''' <summary>
    ''' The item the values were taken from; the library tells items apart by reference.
    ''' </summary>
    Public ReadOnly Property Action As IPlayerAction


    Public ReadOnly Property Name As String


    ''' <summary>
    ''' The item as the message list names it (its <see cref="Object.ToString"/>).
    ''' </summary>
    Public ReadOnly Property Text As String


    ''' <summary>
    ''' Enabled and not out of play by its reference (<see cref="IPlayerAction.IsDisabledByReference"/>).
    ''' </summary>
    Public ReadOnly Property IsEnabled As Boolean

    Public ReadOnly Property CanExecute As Boolean

    Public ReadOnly Property ExecutionType As ExecutionTypes


    Public ReadOnly Property DelayType As DelayTypes

    Public ReadOnly Property DelayReference As DelayReferences

    Public ReadOnly Property DelayBefore As TimeSpan


    Public ReadOnly Property HasDuration As Boolean

    Public ReadOnly Property Duration As TimeSpan

    Public ReadOnly Property StartPosition As TimeSpan

    Public ReadOnly Property StopPosition As TimeSpan


    ''' <summary>
    ''' The reference action as the structure arranged it.
    ''' </summary>
    Public ReadOnly Property ReferenceAction As IPlayerAction


    ''' <summary>
    ''' The next main action as the structure arranged it.
    ''' </summary>
    Public ReadOnly Property NextAction As IPlayerAction


    ''' <summary>
    ''' A copy of the item's parallels, in their order.
    ''' </summary>
    Public ReadOnly Property Parallels As IReadOnlyList(Of IPlayerAction)


    ''' <summary>
    ''' A copy of the targets of an effect; empty for any other item.
    ''' </summary>
    Public ReadOnly Property Targets As IReadOnlyList(Of ISoundProducer)

#End Region


#Region " Init and clean-up "

    Private Sub New(act As IPlayerAction)
        Action = act
        Name = act.Name
        Text = act.ToString()
        IsEnabled = act.IsEnabled AndAlso Not act.IsDisabledByReference
        CanExecute = act.CanExecute
        ExecutionType = act.ExecutionType
        DelayType = act.DelayType
        DelayReference = act.DelayReference
        DelayBefore = act.DelayBefore
        HasDuration = act.HasDuration
        Duration = act.Duration
        StartPosition = act.StartPosition
        StopPosition = act.StopPosition
        ReferenceAction = act.ReferenceAction
        NextAction = act.NextAction
        Parallels = If(act.Parallels?.ToList(), New List(Of IPlayerAction)())
        Targets = If(TryCast(act, ISoundAutomation)?.TargetList?.ToList(), New List(Of ISoundProducer)())
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Copy the values of the given item now.
    ''' </summary>
    ''' <remarks>Call it on the thread that owns the item (the UI thread for a playlist item).</remarks>
    Public Shared Function Take(act As IPlayerAction) As ActionValues
        Return New ActionValues(act)
    End Function

#End Region

End Class
