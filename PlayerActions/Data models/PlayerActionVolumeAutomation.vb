Imports System.Xml.Serialization
Imports AudioPlayerLibrary
Imports Common


''' <summary>
''' An audio effect, regulating volume over time.
''' </summary>
<Serializable()>
Public Class PlayerActionEffect
    Inherits PlayerActionAutomation

#Region " AutomationPointList notifying property "

    Private WithEvents mAutomationPointList As New AutomationPointCollection()


    ''' <summary>
    ''' A list of points to use for the effect.
    ''' </summary>
    ''' <remarks>
    ''' To allow serialization, the original list must be returned,
    ''' as Add method is called on it.
    ''' </remarks>
    Public Property AutomationPointList As AutomationPointCollection
        Get
            Return mAutomationPointList
        End Get
        Set(value As AutomationPointCollection)
            mAutomationPointList.Clear()

            For Each pt In value
                mAutomationPointList.Add(pt)
            Next

            RaisePropertyChanged(Function() AutomationPointList)
        End Set
    End Property


    Private Sub AutomationPointListChangedHandler() Handles mAutomationPointList.ListChanged
        If Not IsPlaying Then SetInitialVolume()
        RaisePropertyChanged(Function() AutomationPointList)
    End Sub

#End Region


#Region " EffectiveVolume non-persistent read-only notifying property "

    Private mEffectiveVolume As Double


    ''' <summary>
    ''' The effective value.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public Property EffectiveVolume As Double
        Get
            Return mEffectiveVolume
        End Get
        Private Set(value As Double)
            If EffectiveVolume = value Then Return

            mEffectiveVolume = value
            RaisePropertyChanged(Function() EffectiveVolume)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Used for deserialization.
    ''' </summary>
    Public Sub New()
        ' Do nothing
    End Sub


    ''' <summary>
    ''' Used for inserting in code, adds two fade points.
    ''' </summary>
    Public Sub New(genType As GeneratedVolumeAutomationTypes, Optional dur As TimeSpan? = Nothing)
        If Not dur.HasValue Then
            Dim conf = InterfaceMapper.GetImplementation(Of IEffectDurationConfiguration)()
            dur = conf.DefaultDuration
        End If

        ExecutionType = ExecutionTypes.MainContinuePrev
        SetDefaults(genType, dur.Value)
    End Sub


    ''' <summary>
    ''' Set default values.
    ''' </summary>
    ''' <remarks>The name is that of an effect added by hand; the generated fades are named by their generator.</remarks>
    Private Sub SetDefaults(genType As GeneratedVolumeAutomationTypes, dur As TimeSpan)
        If genType = GeneratedVolumeAutomationTypes.FadeOut Then
            Name = "Fade out"
            mAutomationPointList.Add(New AutomationPoint(0, 1))
            mAutomationPointList.Add(New AutomationPoint(dur.TotalMilliseconds, 0))
            HasDuration = True
        Else
            Name = "Fade in"
            mAutomationPointList.Add(New AutomationPoint(0, 0))
            mAutomationPointList.Add(New AutomationPoint(dur.TotalMilliseconds, 1))
        End If

        Duration = dur

        SetInitialVolume()
    End Sub

#End Region


#Region " PlayerAction overrides "

    ''' <summary>
    ''' The highest point of a "Set" effect; an effect applied to its targets' volume has no volume of its own.
    ''' </summary>
    Friend Overrides ReadOnly Property VolumeTop As Single?
        Get
            If OperationType <> EffectOperationTypes.Assign OrElse AutomationPointList.Count = 0 Then Return Nothing

            Return AutomationPointList.Max(Function(pt) pt.Y)
        End Get
    End Property


    Friend Overrides Sub ScaleVolume(factor As Double)
        If OperationType <> EffectOperationTypes.Assign Then Return

        For Each pt In AutomationPointList
            pt.Y = CalculateVolume(pt.Y, factor)
        Next
    End Sub

#End Region


#Region " Effect functionality "

    ''' <summary>
    ''' Set targets' volume to the interpolated value.
    ''' </summary>
    Protected Overrides Sub ApplyEffect(op As EffectOperationTypes)
        Dim pos = PlayPosition.TotalMilliseconds
        EffectiveVolume = GetAnimationValue(pos, AutomationPointList)

        For Each target In TargetList.Where(Function(t) t.IsPlaying).ToList()
            Select Case op
                Case EffectOperationTypes.Assign
                    target.SetEffectiveVolume(Me, EffectiveVolume)

                Case EffectOperationTypes.Multiply
                    target.SetEffectiveVolume(Me, target.Volume * EffectiveVolume)

                Case EffectOperationTypes.ChainMultiply
                    target.SetEffectiveVolume(Me, target.GetEffectiveVolume() * EffectiveVolume)

                Case EffectOperationTypes.Bypass
                    ' Bypass, keep the original volume
                    target.SetEffectiveVolume(Me, target.Volume)
            End Select
        Next

        If HasDuration AndAlso pos >= DurationSerialized Then
            For Each target In TargetList
                target.SimulateEndReached()
            Next

            [Stop](False)
        End If
    End Sub


    ''' <summary>
    ''' This effect's step in its target's chain of volume effects at the current play position.
    ''' </summary>
    ''' <param name="previous">The volume the earlier effects of the chain reached</param>
    ''' <param name="own">The target's saved volume</param>
    Friend Function ChainVolume(previous As Double, own As Double) As Double
        Select Case OperationType
            Case EffectOperationTypes.Assign
                Return EffectiveVolume

            Case EffectOperationTypes.Multiply
                Return own * EffectiveVolume

            Case EffectOperationTypes.ChainMultiply
                Return previous * EffectiveVolume

            Case Else
                Return own
        End Select
    End Function


    Private Sub SetInitialVolume()
        EffectiveVolume = GetAnimationValue(
            PlayPosition.TotalMilliseconds, AutomationPointList)
    End Sub

#End Region

End Class
