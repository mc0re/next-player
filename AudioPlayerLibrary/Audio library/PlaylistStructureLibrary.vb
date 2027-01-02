Public NotInheritable Class PlaylistStructureLibrary

#Region " Helper class "

    Private Class StructureDataDuringCalc

        Public Property GlobalParallelCount As Integer

        Public Property ParIndex As Integer

        Public Property LastMainAction As IPlayerAction

        ''' <summary>
        ''' The main action that owns the parallels below it: the last one that is not an effect row.
        ''' </summary>
        Public Property ParallelOwner As IPlayerAction

        ''' <summary>
        ''' The parallels between <see cref="LastMainAction"/> and the action being arranged.
        ''' </summary>
        Public Property ParallelsBelowLastMain As New List(Of IPlayerAction)

        Public Property LastMainProducer As ISoundProducer

        Public Property LastParallelProducer As ISoundProducer

        Public Property MainProducerLine As New List(Of ISoundProducer)

        Public Property LastParallelAction As IPlayerAction

        Public Property EffectsOf As New Dictionary(Of ISoundProducer, List(Of ISoundAutomation))()

        Public Property TargetsOf As New Dictionary(Of ISoundAutomation, List(Of ISoundProducer))()


        ''' <summary>
        ''' The effect acts on the producer.
        ''' </summary>
        Public Sub Link(effect As ISoundAutomation, producer As ISoundProducer)
            If Not EffectsOf.ContainsKey(producer) Then
                EffectsOf(producer) = New List(Of ISoundAutomation)()
            End If

            If Not TargetsOf.ContainsKey(effect) Then
                TargetsOf(effect) = New List(Of ISoundProducer)()
            End If

            EffectsOf(producer).Add(effect)
            TargetsOf(effect).Add(producer)
        End Sub

    End Class


    ''' <summary>
    ''' What the rows below refer to while <see cref="GetCutOffRows"/> goes through the list, the disabled tracks and the
    ''' rows cut off included.
    ''' </summary>
    Private Class ReferenceSlots

        Public Property LastMain As IPlayerAction

        Public Property LastMainProducer As IPlayerAction

        ''' <summary>
        ''' The main action the effect rows and the parallels below belong to: the last one that is not an effect row.
        ''' </summary>
        Public Property Owner As IPlayerAction

        Public Property LastParallel As IPlayerAction

        Public Property LastParallelProducer As IPlayerAction

        ''' <summary>
        ''' The cutting tracks and the rows cut off so far.
        ''' </summary>
        Public Property Dead As New HashSet(Of IPlayerAction)()


        ''' <summary>
        ''' Whether the row is an effect or a parallel that refers to a dead one: it belongs to it (an effect row or a
        ''' parallel below it), starts from it, or has it as its "last" target.
        ''' </summary>
        ''' <remarks>A main-line row that is no effect is never cut off: its reference moves to the row above.</remarks>
        Public Function RefersToDead(act As IPlayerAction) As Boolean
            Dim isParallel = act.ExecutionType = ExecutionTypes.Parallel
            Dim asEffect = TryCast(act, ISoundAutomation)
            If Not isParallel AndAlso asEffect Is Nothing Then Return False
            If IsDead(Owner) Then Return True

            If act.DelayType <> DelayTypes.Manual Then
                Select Case act.DelayReference
                    Case DelayReferences.LastAction
                        If IsDead(If(isParallel, If(LastParallel, LastMain), LastMain)) Then Return True

                    Case DelayReferences.LastProducer
                        If IsDead(If(isParallel, If(LastParallelProducer, LastMainProducer), LastMainProducer)) Then Return True
                End Select
            End If

            ' A global parallel has no preset targets
            If asEffect Is Nothing OrElse (isParallel AndAlso Owner Is Nothing) Then Return False

            Return (asEffect.EffectTargetMain = EffectTargets.Last AndAlso IsDead(LastMainProducer)) OrElse
                   (asEffect.EffectTargetParallel = EffectTargets.Last AndAlso IsDead(LastParallelProducer))
        End Function


        ''' <summary>
        ''' The row is passed: the rows below refer to it as the structure will arrange them.
        ''' </summary>
        Public Sub Pass(act As IPlayerAction)
            Dim isProducer = TypeOf act Is ISoundProducer

            If act.ExecutionType = ExecutionTypes.Parallel Then
                LastParallel = act

                If isProducer Then
                    LastParallelProducer = act
                End If
            Else
                If TypeOf act IsNot ISoundAutomation OrElse Owner Is Nothing Then
                    Owner = act
                End If

                If isProducer Then
                    LastMainProducer = act
                End If

                LastMain = act
                LastParallel = Nothing
                LastParallelProducer = Nothing
            End If
        End Sub


        Private Function IsDead(act As IPlayerAction) As Boolean
            Return act IsNot Nothing AndAlso Dead.Contains(act)
        End Function

    End Class

#End Region


#Region " API "

    ''' <summary>
    ''' Get the first playable on the main line producer.
    ''' </summary>
    Public Shared Function GetFirstAction(list As IEnumerable(Of IPlayerAction)) As IPlayerAction
        If list Is Nothing Then Return Nothing

        Return list.
               Where(Function(act) act.ExecutionType <> ExecutionTypes.Parallel AndAlso
                                   act.CanExecute AndAlso
                                   IsInPlay(act) AndAlso
                                   TypeOf act Is ISoundProducer
               ).FirstOrDefault()
    End Function


    ''' <summary>
    ''' Collect global parallel actions from the playlist: the playable parallels before the first main action.
    ''' </summary>
    ''' <remarks>Changes no item.</remarks>
    Public Shared Function GetGlobalParallels(list As IEnumerable(Of IPlayerAction)) As List(Of IPlayerAction)
        If list Is Nothing Then Return New List(Of IPlayerAction)()

        Return list.
               TakeWhile(Function(a) a.ExecutionType = ExecutionTypes.Parallel OrElse Not a.CanExecute OrElse Not IsInPlay(a)).
               Where(Function(a) a.CanExecute AndAlso IsInPlay(a)).
               ToList()
    End Function


    ''' <summary>
    ''' The enabled effects and parallels cut off by the given tracks: those that refer to one of them, or to a row cut
    ''' off, as an effect row or a parallel below it, by their start, or as an effect's "last" target.
    ''' </summary>
    ''' <param name="isCutting">Whether the row is a track that cuts off the rows referring to it (disabled, deleted)</param>
    ''' <remarks>
    ''' Changes no item. A main-line row that is no effect (a track, also a cross-fade, a text, a slide) is never cut off:
    ''' its reference moves to the row above, and the rows below it belong to it. Any other disabled track is referred to
    ''' like an enabled one; a disabled row that is no track is passed as if it were not there, as the structure passes it.
    ''' </remarks>
    Public Shared Function GetCutOffRows(list As IEnumerable(Of IPlayerAction),
                                         isCutting As Func(Of IPlayerAction, Boolean)) As HashSet(Of IPlayerAction)
        Dim slots As New ReferenceSlots()
        Dim cutOff As New HashSet(Of IPlayerAction)()

        For Each act In list.Where(Function(a) a.CanExecute AndAlso (a.IsEnabled OrElse TypeOf a Is ISoundProducer))
            If isCutting(act) Then
                slots.Dead.Add(act)
            ElseIf act.IsEnabled AndAlso slots.RefersToDead(act) Then
                slots.Dead.Add(act)
                cutOff.Add(act)
            End If

            slots.Pass(act)
        Next

        Return cutOff
    End Function


    ''' <summary>
    ''' The global parallels by the same rule, from values taken before (<see cref="PlaylistSnapshot"/>).
    ''' </summary>
    Public Shared Function GetGlobalParallels(list As IEnumerable(Of ActionValues)) As List(Of IPlayerAction)
        Return list.
               TakeWhile(Function(v) v.ExecutionType = ExecutionTypes.Parallel OrElse Not v.CanExecute OrElse Not v.IsEnabled).
               Where(Function(v) v.CanExecute AndAlso v.IsEnabled).
               Select(Function(v) v.Action).
               ToList()
    End Function


    ''' <summary>
    ''' The first playable main producer by the rule of <see cref="GetFirstAction(IEnumerable(Of IPlayerAction))"/>,
    ''' from values taken before.
    ''' </summary>
    Public Shared Function GetFirstAction(list As IEnumerable(Of ActionValues)) As IPlayerAction
        Return list.
               FirstOrDefault(Function(v) v.ExecutionType <> ExecutionTypes.Parallel AndAlso
                                          v.CanExecute AndAlso
                                          v.IsEnabled AndAlso
                                          TypeOf v.Action Is ISoundProducer)?.
               Action
    End Function


    ''' <summary>
    ''' Go through list items and adjust their structure-related properties.
    ''' </summary>
    ''' <remarks>
    ''' A disabled track takes the rows that refer to it out of play (<see cref="IPlayerAction.IsDisabledByReference"/>,
    ''' <see cref="GetCutOffRows"/>): they are arranged as disabled rows.
    ''' </remarks>
    Public Shared Function ArrangeStructure(list As ICollection(Of IPlayerAction)) As PlaylistStructureData
        Dim cutOff = GetCutOffRows(list, Function(a) Not a.IsEnabled AndAlso TypeOf a Is ISoundProducer)

        For Each act In list
            act.IsDisabledByReference = cutOff.Contains(act)
        Next

        ' Clear the items
        ClearStructureInfo(list)

        ' Process the global parallels; they are numbered first, the parallels of each main action after them
        Dim parallels = GetGlobalParallels(list)

        For Each act In parallels
            act.IsGlobalParallel = True
        Next

        ' Now, go through all items.
        ' Set parallels tree and parent, effects tree, reference, NextAction, ParallelIndex.
        Dim globalIndex As Integer = 1
        Dim cache = New StructureDataDuringCalc With {
            .GlobalParallelCount = parallels.Where(Function(a) a.DelayType = DelayTypes.Manual).Count()
        }

        For Each act In list
            act.Index = globalIndex
            act.HasParallelIndex = False
            globalIndex += 1

            ' A skipped action (disabled, or out of play by its reference) refers to nothing and is followed by nothing
            If Not IsInPlay(act) OrElse Not act.CanExecute Then
                act.ReferenceAction = Nothing
                act.NextAction = Nothing
                Continue For
            End If

            If act.ExecutionType = ExecutionTypes.Parallel Then
                ' Parallel action
                ArrangeParallelAction(act, cache)
            Else
                ' Main action
                ArrangeMainAction(act, cache)
            End If
        Next

        ' The last main action is followed by nothing
        If cache.LastMainAction IsNot Nothing Then
            cache.LastMainAction.NextAction = Nothing
        End If

        ApplyEffectLinks(list, cache)

        Dim data As New PlaylistStructureData With {
            .MaxActions = list.Count,
            .GlobalParallelList = parallels,
            .GlobalParallelCount = cache.GlobalParallelCount,
            .MaxParallels = If(list.Any(), list.Max(Function(a) a.ParallelIndex), 0)
        }

        Return data
    End Function

#End Region


#Region " Structure utility "

    ''' <summary>
    ''' Enabled and not out of play by its reference.
    ''' </summary>
    Private Shared Function IsInPlay(act As IPlayerAction) As Boolean
        Return act.IsEnabled AndAlso Not act.IsDisabledByReference
    End Function


    ''' <summary>
    ''' Clear up items, in <see cref="ArrangeStructure"/> they are only added to.
    ''' </summary>
    ''' <remarks>
    ''' The effects of a producer and the targets of an effect are not cleared: <see cref="ApplyEffectLinks"/> replaces
    ''' them when they change. The generated effects of a producer (cross-fade) belong to the playback, which drops them
    ''' when the producer is at rest: a running or pending fade keeps acting on its producer through an edit.
    ''' </remarks>
    Private Shared Sub ClearStructureInfo(list As IEnumerable(Of IPlayerAction))
        For Each act In list
            act.IsGlobalParallel = False
            act.ParallelParent = Nothing
            act.Parallels.Clear()
        Next
    End Sub


    ''' <summary>
    ''' Give every producer its effects and every effect its targets as arranged: a list that stays the same keeps its
    ''' instance, one that differs is replaced as a whole.
    ''' </summary>
    ''' <remarks>
    ''' The playback worker reads these lists in a tick (the position update): it never sees one cleared and half
    ''' refilled, and an edit that does not change them does not touch them.
    ''' </remarks>
    Private Shared Sub ApplyEffectLinks(list As IEnumerable(Of IPlayerAction), cache As StructureDataDuringCalc)
        For Each act In list
            Dim asProducer = TryCast(act, ISoundProducer)
            Dim asEffect = TryCast(act, ISoundAutomation)

            If asProducer IsNot Nothing Then
                Dim effects = If(cache.EffectsOf.ContainsKey(asProducer),
                                 cache.EffectsOf(asProducer),
                                 New List(Of ISoundAutomation)())

                If Not asProducer.Effects.SequenceEqual(effects) Then
                    asProducer.Effects = effects
                End If
            ElseIf asEffect IsNot Nothing Then
                Dim targets = If(cache.TargetsOf.ContainsKey(asEffect),
                                 cache.TargetsOf(asEffect),
                                 New List(Of ISoundProducer)())

                If Not asEffect.TargetList.SequenceEqual(targets) Then
                    asEffect.TargetList = targets
                End If
            End If
        Next
    End Sub


    ''' <summary>
    ''' Adjust main action, add it to the structure cache.
    ''' </summary>
    ''' <remarks>
    ''' An effect row runs on the action above it: the parallels below it belong to that action and are numbered on.
    ''' </remarks>
    Private Shared Sub ArrangeMainAction(act As IPlayerAction, cache As StructureDataDuringCalc)
        ' Set Next for the previous main action to this main action
        If cache.LastMainAction IsNot Nothing Then
            cache.LastMainAction.NextAction = act
        End If

        ' Initialize parallel-line-related properties
        If TypeOf act IsNot ISoundAutomation OrElse cache.ParallelOwner Is Nothing Then
            cache.ParallelOwner = act
            cache.ParIndex = cache.GlobalParallelCount
        End If

        ' Find a reference
        Select Case act.DelayReference
            Case DelayReferences.LastAction
                act.ReferenceAction = cache.LastMainAction

            Case DelayReferences.LastProducer
                act.ReferenceAction = cache.LastMainProducer

            Case Else
                ' Manual start or clock reference
                act.ReferenceAction = Nothing
        End Select

        ' Then add to the list and modify the reference points
        Dim asProducer = TryCast(act, ISoundProducer)
        Dim asEffect = TryCast(act, ISoundAutomation)

        If asProducer IsNot Nothing Then
            AmendMainProducerLine(asProducer, cache)
            cache.LastMainProducer = asProducer

        ElseIf asEffect IsNot Nothing AndAlso cache.LastMainProducer IsNot Nothing Then
            SetEffectTargets(asEffect, cache)
        End If

        cache.LastParallelAction = Nothing
        cache.LastParallelProducer = Nothing
        cache.LastMainAction = act
        cache.ParallelsBelowLastMain.Clear()
    End Sub


    ''' <summary>
    ''' Put a parallel action into the structure.
    ''' </summary>
    Private Shared Sub ArrangeParallelAction(act As IPlayerAction, cache As StructureDataDuringCalc)
        ' The last main action that is not an effect row is its parent, it's a child of that parent
        act.ParallelParent = cache.ParallelOwner

        If cache.ParallelOwner IsNot Nothing Then
            cache.ParallelOwner.Parallels.Add(act)
        End If

        cache.ParallelsBelowLastMain.Add(act)

        ' If the action cannot be executed, this is where processing end
        act.HasParallelIndex = False
        If Not act.CanExecute Then Return
        If Not act.IsEnabled Then Return

        ' Find a reference
        Select Case act.DelayReference
            Case DelayReferences.LastAction
                act.ReferenceAction = If(cache.LastParallelAction, cache.LastMainAction)

            Case DelayReferences.LastProducer
                act.ReferenceAction = If(cache.LastParallelProducer, cache.LastMainProducer)

            Case Else
                ' Manual start, wall clock or playlist clock
                act.ReferenceAction = Nothing
        End Select

        ' Then add to the list and modify the running references
        Dim asProducer = TryCast(act, ISoundProducer)
        Dim asEffect = TryCast(act, ISoundAutomation)

        If asProducer IsNot Nothing Then
            cache.LastParallelProducer = asProducer

        ElseIf asEffect IsNot Nothing Then
            SetEffectTargets(asEffect, cache)
        End If

        cache.LastParallelAction = act

        ' Set parallel index for manual starts
        If act.DelayType <> DelayTypes.Manual Then Return

        cache.ParIndex += 1
        act.ParallelIndex = cache.ParIndex
        act.HasParallelIndex = True
    End Sub


    ''' <summary>
    ''' Build a line of possibly simultaneous main-line producers, for applied effects.
    ''' </summary>
    Private Shared Sub AmendMainProducerLine(act As ISoundProducer, cache As StructureDataDuringCalc)
        If act.ExecutionType <> ExecutionTypes.MainContinuePrev Then
            cache.MainProducerLine.Clear()
        End If

        cache.MainProducerLine.Add(act)
    End Sub


    ''' <summary>
    ''' This is a sound effect, adjust effect targets.
    ''' </summary>
    Private Shared Sub SetEffectTargets(act As ISoundAutomation, cache As StructureDataDuringCalc)
        ' No presets for global parallels
        If act.IsGlobalParallel Then Return

        ' Set up effect targets for main line
        If act.EffectTargetMain = EffectTargets.Last AndAlso cache.LastMainProducer IsNot Nothing Then
            cache.Link(act, cache.LastMainProducer)

        ElseIf act.EffectTargetMain = EffectTargets.All Then
            For Each main In cache.MainProducerLine
                cache.Link(act, main)
            Next
        End If

        ' Set up effect targets for parallel line
        If act.EffectTargetParallel = EffectTargets.Last AndAlso cache.LastParallelProducer IsNot Nothing Then
            cache.Link(act, cache.LastParallelProducer)

        ElseIf act.EffectTargetParallel = EffectTargets.All Then
            For Each parProducer In cache.ParallelsBelowLastMain.OfType(Of ISoundProducer)()
                cache.Link(act, parProducer)
            Next
        End If
    End Sub

#End Region

End Class
