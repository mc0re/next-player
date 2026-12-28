Public Class AudioActions

#Region " Properties "

    Public Property StartingProducers As New List(Of ISoundProducer)()

    Public Property StartingNonProducers As New List(Of IPlayerAction)()

    Public Property Pausing As New List(Of IPlayerAction)()

    Public Property Stopping As New List(Of IPlayerAction)()

    Public Property Resuming As New List(Of IPlayerAction)()


    ''' <summary>
    ''' Starting items that begin elsewhere than at their start (from the mark, or caught up with it), with that
    ''' position: prepare a producer with <see cref="ISoundProducer.PrepareStartAt"/> (a position in the file), an
    ''' effect with <see cref="ISoundAutomation.PrepareStartAt"/> (a position in the effect).
    ''' </summary>
    Public Property StartPositions As New Dictionary(Of IPlayerAction, TimeSpan)()


    ''' <summary>
    ''' The number the library gave each start: once the UI thread has started the items, it reports them back
    ''' (<see cref="AudioPlaybackLibrary.ActionsStarted"/>).
    ''' </summary>
    Public Property StartNumbers As New Dictionary(Of IPlayerAction, Integer)()

#End Region


#Region " API "

    ''' <summary>
    ''' Add the actions that follow these ones.
    ''' </summary>
    ''' <remarks>
    ''' An item that <paramref name="other"/> stops while these actions start it is not started at all: the stop came
    ''' later (a cross-fade fired in the same call). An item that <paramref name="other"/> starts while these actions
    ''' resume it starts afresh instead.
    ''' </remarks>
    Public Sub Merge(other As AudioActions)
        For Each act In other.Stopping
            ' Not started, or stopped already before this start
            If CancelStart(act) Then Continue For

            Stopping.Add(act)
        Next

        Resuming.RemoveAll(Function(a) other.StartingNonProducers.Contains(a) OrElse
                                       other.StartingProducers.Contains(TryCast(a, ISoundProducer)))

        StartingProducers.AddRange(other.StartingProducers)
        StartingNonProducers.AddRange(other.StartingNonProducers)
        Pausing.AddRange(other.Pausing)
        Resuming.AddRange(other.Resuming)

        For Each pair In other.StartPositions
            StartPositions(pair.Key) = pair.Value
        Next

        For Each pair In other.StartNumbers
            StartNumbers(pair.Key) = pair.Value
        Next
    End Sub


    Public Function IsEmpty() As Boolean
        Dim hasAny = StartingProducers.Any() OrElse
            StartingNonProducers.Any() OrElse
            Pausing.Any() OrElse
            Stopping.Any() OrElse
            Resuming.Any()

        Return Not hasAny
    End Function


    Public Function GetStartingActions() As ICollection(Of IPlayerAction)
        Return StartingNonProducers.Concat(
               StartingProducers).Concat(
               Resuming).ToList()
    End Function


    ''' <summary>
    ''' Take an item out of the starting ones, as if it had not been started.
    ''' </summary>
    ''' <returns>Whether it was starting</returns>
    Public Function CancelStart(act As IPlayerAction) As Boolean
        StartPositions.Remove(act)
        StartNumbers.Remove(act)

        Dim count = StartingNonProducers.RemoveAll(Function(a) a Is act) +
                    StartingProducers.RemoveAll(Function(a) a Is act)

        Return count > 0
    End Function

#End Region

End Class
