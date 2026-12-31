Imports Common


''' <summary>
''' Describes the sound modifications, when it is played
''' from the given physical channel as though it would've been
''' played from a point in space.
''' Contains a collection of modifiers with different parameters
''' (in particular, different delays), which shall be mixed together.
''' </summary>
Public Class ChannelModifierCollection
	Inherits List(Of ChannelModifier)

#Region " Constants "

	''' <summary>
	''' How near a delay must be to a whole frame to count as one [frames]: a delay of 1000 ms in milliseconds as a
	''' Single is exact to about 0.003 frames.
	''' </summary>
	Public Const FramePrecision As Double = 0.01

#End Region


#Region " Init and clean-up "

	Public Sub New()
		' Do nothing
	End Sub


	Public Sub New(capacity As Integer)
		MyBase.New(capacity)
	End Sub

#End Region


#Region " API "

	''' <summary>
	''' Provide a smooth transition from the old coefficient list to Me.
	''' </summary>
	''' <param name="progress">0 - full "from", 1 - full "to" (Me)</param>
	Public Function Transition(fromModif As ChannelModifierCollection, progress As Single) As ChannelModifierCollection
		If fromModif Is Nothing Then Return Me
		' Exact ends: a long blend would otherwise hold its first and last part and then step
		If progress <= 0 Then Return fromModif
		If progress >= 1 Then Return Me

		Dim maxLen = Math.Max(fromModif.Count, Count)
		Dim res As New ChannelModifierCollection(maxLen)
		For idx = 0 To maxLen - 1
			Dim fromMod = If(idx < fromModif.Count, fromModif(idx), Nothing)
			Dim toMod = If(idx < Count, Me(idx), Nothing)
			res.Add(Transition(fromMod, toMod, progress))
		Next

		Return res
	End Function


	''' <summary>
	''' The same modifiers with their delays rounded to whole frames of <paramref name="sampleRate"/>; Me when they are.
	''' </summary>
	''' <remarks>
	''' A blend moves a delay between two whole frames, so it starts and ends on a sample without a step.
	''' </remarks>
	Public Function ToWholeFrames(sampleRate As Integer) As ChannelModifierCollection
		Dim framesPerMs = sampleRate / MillisecondsInSecond
		If TrueForAll(Function(m) IsWholeFrame(m.Delay * framesPerMs)) Then Return Me

		Dim res As New ChannelModifierCollection(Count)

		For Each modif In Me
			Dim coef = Enumerable.Range(0, modif.SourceChannelCount).Select(Function(idx) modif.Volume(idx)).ToArray()
			res.Add(New ChannelModifier(CSng(Math.Round(modif.Delay * framesPerMs) / framesPerMs), coef))
		Next

		Return res
	End Function


	''' <summary>
	''' The same modifiers with every volume times <paramref name="factor"/>; Me for 1.
	''' </summary>
	Public Function Scale(factor As Single) As ChannelModifierCollection
		If factor = 1 Then Return Me

		Dim res As New ChannelModifierCollection(Count)

		For Each modif In Me
			Dim coef = Enumerable.Range(0, modif.SourceChannelCount).Select(Function(idx) modif.Volume(idx) * factor).ToArray()
			res.Add(New ChannelModifier(modif.Delay, coef))
		Next

		Return res
	End Function


	''' <summary>
	''' Whether a delay in frames is a whole number of frames, within the precision of a Single.
	''' </summary>
	Public Shared Function IsWholeFrame(frames As Double) As Boolean
		Return Math.Abs(frames - Math.Round(frames)) < FramePrecision
	End Function

#End Region


#Region " Utility "

	''' <summary>
	''' Create a transitional modifier.
	''' </summary>
	''' <param name="fromMod">From or Nothing</param>
	''' <param name="toMod">To or Nothing</param>
	''' <param name="progress">0 - full "from", 1 - full "to" (Me)</param>
	Private Function Transition(fromMod As ChannelModifier, toMod As ChannelModifier, progress As Single) As ChannelModifier
		Dim srcCnt = If(fromMod, toMod).SourceChannelCount
		Dim coef = New Single(srcCnt - 1) {}

		For srcIdx = 0 To srcCnt - 1
			Dim coefFrom = If(fromMod Is Nothing, 0, fromMod.Volume(srcIdx))
			Dim coefTo = If(toMod Is Nothing, 0, toMod.Volume(srcIdx))
			coef(srcIdx) = coefTo * progress + coefFrom * (1 - progress)
		Next

		' From or to silence the delay stays: a delay moving while the sound comes up would bend its pitch
		Dim delayTo = If(toMod Is Nothing, fromMod.Delay, toMod.Delay)
		Dim delayFrom = If(fromMod Is Nothing, delayTo, fromMod.Delay)
		Dim delay = delayTo * progress + delayFrom * (1 - progress)

		Return New ChannelModifier(delay, coef)
	End Function

#End Region

End Class
