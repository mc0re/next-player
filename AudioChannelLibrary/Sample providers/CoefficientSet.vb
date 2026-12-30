''' <summary>
''' The coefficients of one link as the audio thread plays them: per modifier its delay and a volume per source channel,
''' in arrays that are reused, so a blend needs no new objects.
''' </summary>
''' <remarks>
''' Audio thread only. The values follow <see cref="ChannelModifier"/> (a volume beyond the modifier's source channels is
''' 0) and a transition is computed as <see cref="ChannelModifierCollection.Transition"/> computes it.
''' </remarks>
Friend NotInheritable Class CoefficientSet

#Region " Fields "

    ''' <summary>
    ''' The number of source channels a modifier holds volumes for here.
    ''' </summary>
    Private ReadOnly mChannels As Integer


    Private mDelays As Single()


    ''' <summary>
    ''' The source channel count of each modifier (<see cref="ChannelModifier.SourceChannelCount"/>).
    ''' </summary>
    Private mCounts As Integer()


    ''' <summary>
    ''' The volumes, <see cref="mChannels"/> per modifier.
    ''' </summary>
    Private mVolumes As Single()

#End Region


#Region " Properties "

    ''' <summary>
    ''' The number of modifiers.
    ''' </summary>
    Public ReadOnly Property Count As Integer

#End Region


#Region " Init and clean-up "

    ''' <param name="channels">The source channels of the input</param>
    ''' <param name="capacity">The modifiers to prepare for; more make the arrays grow</param>
    Public Sub New(channels As Integer, capacity As Integer)
        mChannels = channels
        Allocate(Math.Max(1, capacity))
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The delay of a modifier (ms).
    ''' </summary>
    Public Function Delay(modifierIdx As Integer) As Single
        Return mDelays(modifierIdx)
    End Function


    ''' <summary>
    ''' The volume of a source channel through a modifier.
    ''' </summary>
    Public Function Volume(modifierIdx As Integer, srcIdx As Integer) As Single
        Return mVolumes(modifierIdx * mChannels + srcIdx)
    End Function


    ''' <summary>
    ''' Take the coefficients of a collection.
    ''' </summary>
    ''' <remarks>Allocates only when the collection has more modifiers than any before.</remarks>
    Public Sub CopyFrom(coef As ChannelModifierCollection)
        EnsureCapacity(coef.Count)
        _Count = coef.Count

        For modIdx = 0 To coef.Count - 1
            Dim modif = coef(modIdx)
            mDelays(modIdx) = modif.Delay
            mCounts(modIdx) = modif.SourceChannelCount

            For srcIdx = 0 To mChannels - 1
                mVolumes(modIdx * mChannels + srcIdx) = modif.Volume(srcIdx)
            Next
        Next
    End Sub


    ''' <summary>
    ''' Take the coefficients of another set.
    ''' </summary>
    Public Sub CopyFrom(other As CoefficientSet)
        EnsureCapacity(other.Count)
        _Count = other.Count
        Array.Copy(other.mDelays, mDelays, other.Count)
        Array.Copy(other.mCounts, mCounts, other.Count)
        Array.Copy(other.mVolumes, mVolumes, other.Count * mChannels)
    End Sub


    ''' <summary>
    ''' Become the transition from <paramref name="fromSet"/> to <paramref name="toSet"/> at
    ''' <paramref name="progress"/>: 0 or less is "from", 1 or more is "to".
    ''' </summary>
    ''' <remarks>
    ''' The arithmetic of <see cref="ChannelModifierCollection.Transition"/>: a modifier present on one side only comes
    ''' from or goes to silence at its own delay.
    ''' </remarks>
    Public Sub SetTransition(fromSet As CoefficientSet, toSet As CoefficientSet, progress As Single)
        If progress <= 0 Then
            CopyFrom(fromSet)
            Return
        End If

        If progress >= 1 Then
            CopyFrom(toSet)
            Return
        End If

        Dim maxLen = Math.Max(fromSet.Count, toSet.Count)
        EnsureCapacity(maxLen)
        _Count = maxLen

        For modIdx = 0 To maxLen - 1
            Dim hasFrom = modIdx < fromSet.Count
            Dim hasTo = modIdx < toSet.Count
            Dim srcCnt = If(hasFrom, fromSet.mCounts(modIdx), toSet.mCounts(modIdx))
            mCounts(modIdx) = srcCnt

            For srcIdx = 0 To mChannels - 1
                Dim idx = modIdx * mChannels + srcIdx

                If srcIdx < srcCnt Then
                    Dim coefFrom = If(hasFrom, fromSet.mVolumes(idx), 0)
                    Dim coefTo = If(hasTo, toSet.mVolumes(idx), 0)
                    mVolumes(idx) = coefTo * progress + coefFrom * (1 - progress)
                Else
                    mVolumes(idx) = 0
                End If
            Next

            ' From or to silence the delay stays
            Dim delayTo = If(hasTo, toSet.mDelays(modIdx), fromSet.mDelays(modIdx))
            Dim delayFrom = If(hasFrom, fromSet.mDelays(modIdx), delayTo)
            mDelays(modIdx) = delayTo * progress + delayFrom * (1 - progress)
        Next
    End Sub

#End Region


#Region " Utility "

    Private Sub EnsureCapacity(modifiers As Integer)
        If modifiers <= mDelays.Length Then Return

        Allocate(Math.Max(modifiers, 2 * mDelays.Length))
    End Sub


    ''' <summary>
    ''' New arrays for the given number of modifiers; the values are not kept.
    ''' </summary>
    Private Sub Allocate(modifiers As Integer)
        mDelays = New Single(modifiers - 1) {}
        mCounts = New Integer(modifiers - 1) {}
        mVolumes = New Single(modifiers * mChannels - 1) {}
    End Sub

#End Region

End Class
