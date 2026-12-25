Imports AudioPlayerLibrary


''' <summary>
''' The relative volume commands: one step between the selected action and all the other actions of the playlist.
''' </summary>
''' <remarks>
''' A step raises one side; only the part of it that would take an action of that side above full volume lowers the
''' other side instead. The others always change by one common factor, so their mutual ratios stay. Volumes are
''' rounded to four decimals (<see cref="PlayerAction.RoundVolume"/>). UI thread: it changes saved properties.
''' </remarks>
Public Class RelativeVolume

#Region " Fields "

    Private ReadOnly mSelected As PlayerAction


    ''' <summary>
    ''' Every other action of the playlist, except the effects acting on the selected one.
    ''' </summary>
    Private ReadOnly mOthers As List(Of PlayerAction)

#End Region


#Region " SelectedFactor read-only property "

    Private mSelectedFactor As Double = 1


    ''' <summary>
    ''' The factor the last step gave the selected action; 1 when it was not changed.
    ''' </summary>
    Public ReadOnly Property SelectedFactor As Double
        Get
            Return mSelectedFactor
        End Get
    End Property

#End Region


#Region " OthersFactor read-only property "

    Private mOthersFactor As Double = 1


    ''' <summary>
    ''' The factor the last step gave all the other actions; 1 when they were not changed.
    ''' </summary>
    Public ReadOnly Property OthersFactor As Double
        Get
            Return mOthersFactor
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <param name="selected">The action the step is for</param>
    ''' <param name="actions">The actions of the playlist (the selected one may be among them)</param>
    Public Sub New(selected As PlayerAction, actions As IEnumerable(Of PlayerAction))
        mSelected = selected
        Dim producer = TryCast(selected, ISoundProducer)
        mOthers = actions.Where(Function(act) act IsNot selected AndAlso Not IsActingOn(act, producer)).ToList()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Raise the selected action by one step; the part it cannot take at full volume lowers all the others.
    ''' </summary>
    ''' <param name="stepSize">The step: 0.05 is a factor of 1.05</param>
    Public Sub StepUp(stepSize As Single)
        Dim factor = 1 + CDbl(stepSize)
        Dim top = mSelected.VolumeTop
        mSelectedFactor = If(top.HasValue, GetFittingFactor({top.Value}, factor), 1)
        mOthersFactor = mSelectedFactor / factor
        Scale()
    End Sub


    ''' <summary>
    ''' Raise all the other actions by one step; the part the loudest of them cannot take at full volume lowers the
    ''' selected action.
    ''' </summary>
    ''' <param name="stepSize">The step: 0.05 is a factor of 1.05</param>
    Public Sub StepDown(stepSize As Single)
        Dim factor = 1 + CDbl(stepSize)
        Dim tops = mOthers.Select(Function(act) act.VolumeTop).Where(Function(top) top.HasValue).Select(Function(top) top.Value)
        mOthersFactor = GetFittingFactor(tops, factor)
        mSelectedFactor = mOthersFactor / factor
        Scale()
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Whether the action is an effect acting on the selected action: it is left alone, lowering it would make the
    ''' selected action softer while it plays.
    ''' </summary>
    Private Shared Function IsActingOn(act As PlayerAction, selected As ISoundProducer) As Boolean
        Dim effect = TryCast(act, PlayerActionAutomation)
        Return effect IsNot Nothing AndAlso selected IsNot Nothing AndAlso effect.TargetList.Contains(selected)
    End Function


    ''' <summary>
    ''' The part of the factor the actions with these highest volumes can take before one of them is at full volume.
    ''' </summary>
    ''' <remarks>A silent action (zero) never limits; one at full volume or above takes nothing.</remarks>
    Private Shared Function GetFittingFactor(tops As IEnumerable(Of Single), factor As Double) As Double
        Dim top = tops.DefaultIfEmpty(0).Max()
        If top <= 0 Then Return factor
        If top >= 1 Then Return 1
        If PlayerAction.RoundVolume(top * factor) <= 1 Then Return factor

        Return 1 / top
    End Function


    ''' <summary>
    ''' Apply the factors of the step.
    ''' </summary>
    Private Sub Scale()
        If mSelectedFactor <> 1 Then
            mSelected.ScaleVolume(mSelectedFactor)
        End If

        If mOthersFactor = 1 Then Return

        For Each act In mOthers
            act.ScaleVolume(mOthersFactor)
        Next
    End Sub

#End Region

End Class
