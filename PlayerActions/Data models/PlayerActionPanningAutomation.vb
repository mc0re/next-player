Imports System.ComponentModel
Imports System.Xml.Serialization
Imports AudioPlayerLibrary
Imports Common


''' <summary>
''' An audio effect, moving its targets' balance (2D) or coordinates (3D) over time.
''' </summary>
''' <remarks>
''' The curves hold -1..1 as the file's balance and coordinates: -1 is left, back or floor, 0 the centre, 1 right,
''' front or ceiling. A curve without points does not move its axis. An offset may leave -1..1: the output limits
''' the balance, coordinates beyond place the sound outside the room.
''' </remarks>
<Serializable>
Public Class PlayerActionPanningAutomation
    Inherits PlayerActionAutomation

#Region " Fields "

    ''' <summary>
    ''' The curves' values (-1..1) at the play position; Nothing for an axis the effect does not move.
    ''' </summary>
    Private mCurveX As Double?


    Private mCurveY As Double?


    Private mCurveZ As Double?

#End Region


#Region " PositionMode notifying property "

    Private mPositionMode As PositionAutomationModes = PositionAutomationModes.Balance


    ''' <summary>
    ''' What the effect moves: the balance (2D, <see cref="AutomationPointList"/>) or the coordinates (3D, X in
    ''' <see cref="AutomationPointList"/>, <see cref="YPointList"/>, <see cref="ZPointList"/>).
    ''' </summary>
    ''' <remarks>The effect only affects targets of the same mode (<see cref="HasUnaffectedTargets"/>).</remarks>
    Public Property PositionMode As PositionAutomationModes
        Get
            Return mPositionMode
        End Get
        Set(value As PositionAutomationModes)
            If mPositionMode = value Then Return

            Dim leftTargets = If(IsPlaying, GetMovedTargets(), New List(Of ISoundProducer)())
            mPositionMode = value

            ' The targets of the old mode go back to their own position, or to what their other effects make of it
            For Each target In leftTargets
                target.SetEffectivePosition(Me, Nothing)
            Next

            UpdateCurveValues()
            RaisePropertyChanged(Function() PositionMode)
            RaisePropertyChanged(Function() HasUnaffectedTargets)
        End Set
    End Property

#End Region


#Region " AutomationPointList notifying property "

    Private WithEvents mAutomationPointList As New AutomationPointCollection() With {.MinimumY = -1}


    ''' <summary>
    ''' The curve of the balance (2D) or of the X coordinate (3D).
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
        If Not IsPlaying Then
            UpdateCurveValues()
        End If

        RaisePropertyChanged(Function() AutomationPointList)
    End Sub

#End Region


#Region " YPointList notifying property "

    Private WithEvents mYPointList As New AutomationPointCollection() With {.MinimumY = -1}


    ''' <summary>
    ''' The curve of the Y coordinate (3D only).
    ''' </summary>
    ''' <remarks>Returns the original list: the serializer adds to it.</remarks>
    Public Property YPointList As AutomationPointCollection
        Get
            Return mYPointList
        End Get
        Set(value As AutomationPointCollection)
            mYPointList.Clear()

            For Each pt In value
                mYPointList.Add(pt)
            Next

            RaisePropertyChanged(Function() YPointList)
        End Set
    End Property


    Private Sub YPointListChangedHandler() Handles mYPointList.ListChanged
        If Not IsPlaying Then
            UpdateCurveValues()
        End If

        RaisePropertyChanged(Function() YPointList)
    End Sub

#End Region


#Region " ZPointList notifying property "

    Private WithEvents mZPointList As New AutomationPointCollection() With {.MinimumY = -1}


    ''' <summary>
    ''' The curve of the Z coordinate (3D only).
    ''' </summary>
    ''' <remarks>Returns the original list: the serializer adds to it.</remarks>
    Public Property ZPointList As AutomationPointCollection
        Get
            Return mZPointList
        End Get
        Set(value As AutomationPointCollection)
            mZPointList.Clear()

            For Each pt In value
                mZPointList.Add(pt)
            Next

            RaisePropertyChanged(Function() ZPointList)
        End Set
    End Property


    Private Sub ZPointListChangedHandler() Handles mZPointList.ListChanged
        If Not IsPlaying Then
            UpdateCurveValues()
        End If

        RaisePropertyChanged(Function() ZPointList)
    End Sub

#End Region


#Region " EffectivePosition non-persistent read-only notifying property "

    Private mEffectivePosition As SoundPosition


    ''' <summary>
    ''' The curves' values (-1..1) at the play position; 0 for an axis the effect does not move.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public Property EffectivePosition As SoundPosition
        Get
            Return mEffectivePosition
        End Get
        Private Set(value As SoundPosition)
            If mEffectivePosition.Equals(value) Then Return

            mEffectivePosition = value
            RaisePropertyChanged(Function() EffectivePosition)
        End Set
    End Property

#End Region


#Region " HasUnaffectedTargets read-only property "

    ''' <summary>
    ''' Whether a target plays in another mode (in 3D or fixed to channels for a 2D effect, by balance or fixed to
    ''' channels for a 3D effect): the effect does not affect it.
    ''' </summary>
    ''' <remarks>Raised when the targets or the mode change, not when a target switches its own mode.</remarks>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public ReadOnly Property HasUnaffectedTargets As Boolean
        Get
            Return TargetList.Any(Function(t) Not IsMovable(t))
        End Get
    End Property


    Private Sub TargetListChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles Me.PropertyChanged
        If args.PropertyName <> NameOf(TargetList) Then Return

        RaisePropertyChanged(Function() HasUnaffectedTargets)
    End Sub

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Used for deserialization.
    ''' </summary>
    Public Sub New()
        OperationType = EffectOperationTypes.Assign
    End Sub


    ''' <summary>
    ''' A new panning effect for the playlist: the balance moves from left to right over the given duration
    ''' (the default effect duration when not given).
    ''' </summary>
    Public Shared Function CreateDefault(Optional dur As TimeSpan? = Nothing) As PlayerActionPanningAutomation
        If Not dur.HasValue Then
            Dim conf = InterfaceMapper.GetImplementation(Of IEffectDurationConfiguration)()
            dur = conf.DefaultDuration
        End If

        Dim effect As New PlayerActionPanningAutomation() With {
            .Name = "Pan left to right",
            .ExecutionType = ExecutionTypes.MainContinuePrev,
            .Duration = dur.Value
        }
        effect.AutomationPointList.Add(New AutomationPoint(0, -1))
        effect.AutomationPointList.Add(New AutomationPoint(dur.Value.TotalMilliseconds, 1))

        Return effect
    End Function

#End Region


#Region " Effect functionality "

    ''' <summary>
    ''' Move the targets of the effect's mode to the curves' values at the play position.
    ''' </summary>
    Protected Overrides Sub ApplyEffect(op As EffectOperationTypes)
        Dim pos = PlayPosition.TotalMilliseconds
        UpdateCurveValues()
        ApplyToTargets(op)

        If HasDuration AndAlso pos >= DurationSerialized Then
            For Each target In TargetList
                target.SimulateEndReached()
            Next

            [Stop](False)
        End If
    End Sub


    ''' <summary>
    ''' Give the playing targets of the effect's mode their effective position.
    ''' </summary>
    ''' <remarks>
    ''' Per axis the effect moves: Assign - the curve's value, ignoring the earlier panning effects; Multiply - the
    ''' curve's value added to the target's own position; ChainMultiply - added to the position after the earlier
    ''' panning effects. Bypass returns the target to its own position. An offset is not limited, so stacked effects
    ''' may pass -1..1 and come back; in 2D the file limits the balance it hands to its output.
    ''' </remarks>
    Private Sub ApplyToTargets(op As EffectOperationTypes)
        For Each target In GetMovedTargets()
            Select Case op
                Case EffectOperationTypes.Assign
                    target.SetEffectivePosition(Me, Combine(target.OwnPosition, False))

                Case EffectOperationTypes.Multiply
                    target.SetEffectivePosition(Me, Combine(target.OwnPosition, True))

                Case EffectOperationTypes.ChainMultiply
                    target.SetEffectivePosition(Me, Combine(target.GetEffectivePosition(), True))

                Case EffectOperationTypes.Bypass
                    target.SetEffectivePosition(Me, Nothing)
            End Select
        Next
    End Sub


    ''' <summary>
    ''' This effect's step in its target's chain of panning effects at the current play position.
    ''' </summary>
    ''' <param name="previous">The position the earlier effects of the chain reached</param>
    ''' <param name="own">The target's own position</param>
    Friend Function ChainPosition(previous As SoundPosition, own As SoundPosition) As SoundPosition
        Select Case OperationType
            Case EffectOperationTypes.Assign
                Return Combine(own, False)

            Case EffectOperationTypes.Multiply
                Return Combine(own, True)

            Case EffectOperationTypes.ChainMultiply
                Return Combine(previous, True)

            Case Else
                Return own
        End Select
    End Function


    ''' <summary>
    ''' The curves' values at the play position, for the axes of the mode.
    ''' </summary>
    Private Sub UpdateCurveValues()
        Dim pos = PlayPosition.TotalMilliseconds
        Dim isCoordinates = PositionMode = PositionAutomationModes.Coordinates

        mCurveX = GetCurveValue(pos, AutomationPointList)
        mCurveY = If(isCoordinates, GetCurveValue(pos, YPointList), Nothing)
        mCurveZ = If(isCoordinates, GetCurveValue(pos, ZPointList), Nothing)

        EffectivePosition = New SoundPosition(
            mCurveX.GetValueOrDefault(), mCurveY.GetValueOrDefault(), mCurveZ.GetValueOrDefault())
    End Sub


    ''' <summary>
    ''' The curve's value at the given position; Nothing for a curve without points.
    ''' </summary>
    Private Function GetCurveValue(pos As Double, pointList As AutomationPointCollection) As Double?
        If pointList.Count = 0 Then Return Nothing

        Return GetAnimationValue(pos, pointList)
    End Function


    ''' <summary>
    ''' The position from the given one and the curves' values: replaced or, as an offset, added.
    ''' </summary>
    Private Function Combine(basePosition As SoundPosition, isOffset As Boolean) As SoundPosition
        Return New SoundPosition(
            CombineAxis(basePosition.X, mCurveX, isOffset),
            CombineAxis(basePosition.Y, mCurveY, isOffset),
            CombineAxis(basePosition.Z, mCurveZ, isOffset))
    End Function


    ''' <summary>
    ''' The playing targets of the effect's mode.
    ''' </summary>
    Private Function GetMovedTargets() As List(Of ISoundProducer)
        Return TargetList.Where(Function(t) t.IsPlaying AndAlso IsMovable(t)).ToList()
    End Function


    ''' <summary>
    ''' Whether the target plays in the effect's mode; a target in another mode, or fixed to channels, is left alone.
    ''' </summary>
    Private Function IsMovable(target As ISoundProducer) As Boolean
        Return Nullable.Equals(Of PositionAutomationModes)(target.PositionMode, PositionMode)
    End Function


    Private Shared Function CombineAxis(baseValue As Double, curve As Double?, isOffset As Boolean) As Double
        If Not curve.HasValue Then Return baseValue

        Return If(isOffset, baseValue + curve.Value, curve.Value)
    End Function

#End Region

End Class
