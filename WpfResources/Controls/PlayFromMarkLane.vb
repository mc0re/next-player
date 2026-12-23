Imports System.ComponentModel
Imports System.Windows.Automation.Peers


''' <summary>
''' A narrow lane above a waveform: a click or a drag in it sets the "play from here" mark.
''' </summary>
''' <remarks>
''' The value is the mark in milliseconds; Maximum is the duration of the file.
''' Presses over the skipped parts (before the start position, after the stop position) are ignored.
''' </remarks>
<TemplatePart(Name:="PART_Indicator", Type:=GetType(FrameworkElement))>
<TemplatePart(Name:="PART_Track", Type:=GetType(FrameworkElement))>
Public Class PlayFromMarkLane
    Inherits PositionedRangeBase

#Region " Constants "

    ''' <summary>
    ''' Room the pennant needs right of the mark, in pixels; nearer to the right end it points left.
    ''' </summary>
    Private Const PennantRoom As Double = 14

#End Region


#Region " PlayFromPosition dependency property "

    Public Shared ReadOnly PlayFromPositionProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(PlayFromPosition), GetType(TimeSpan?), GetType(PlayFromMarkLane),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                      New PropertyChangedCallback(AddressOf MarkPropertyChanged)))


    <Category("Common Properties"), Description("Where a manual start begins; Nothing when there is no mark")>
    Public Property PlayFromPosition As TimeSpan?
        Get
            Return CType(GetValue(PlayFromPositionProperty), TimeSpan?)
        End Get
        Set(value As TimeSpan?)
            SetValue(PlayFromPositionProperty, value)
        End Set
    End Property

#End Region


#Region " StartPosition dependency property "

    Public Shared ReadOnly StartPositionProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(StartPosition), GetType(TimeSpan), GetType(PlayFromMarkLane),
        New PropertyMetadata(TimeSpan.Zero, New PropertyChangedCallback(AddressOf MarkPropertyChanged)))


    <Category("Common Properties"), Description("Start of the played part")>
    Public Property StartPosition As TimeSpan
        Get
            Return CType(GetValue(StartPositionProperty), TimeSpan)
        End Get
        Set(value As TimeSpan)
            SetValue(StartPositionProperty, value)
        End Set
    End Property

#End Region


#Region " StopPosition dependency property "

    Public Shared ReadOnly StopPositionProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(StopPosition), GetType(TimeSpan), GetType(PlayFromMarkLane),
        New PropertyMetadata(TimeSpan.Zero, New PropertyChangedCallback(AddressOf MarkPropertyChanged)))


    <Category("Common Properties"), Description("End of the played part, counted from the end of the file")>
    Public Property StopPosition As TimeSpan
        Get
            Return CType(GetValue(StopPositionProperty), TimeSpan)
        End Get
        Set(value As TimeSpan)
            SetValue(StopPositionProperty, value)
        End Set
    End Property

#End Region


#Region " IsAutoStarted dependency property "

    Public Shared ReadOnly IsAutoStartedProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsAutoStarted), GetType(Boolean), GetType(PlayFromMarkLane))


    <Category("Appearance"), Description("Whether a trigger or a cross-fade starts the action; the mark is then drawn hollow")>
    Public Property IsAutoStarted As Boolean
        Get
            Return CBool(GetValue(IsAutoStartedProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsAutoStartedProperty, value)
        End Set
    End Property

#End Region


#Region " IsPlayFromShown read-only dependency property "

    Private Shared ReadOnly IsPlayFromShownPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsPlayFromShown), GetType(Boolean), GetType(PlayFromMarkLane),
        New PropertyMetadata(False))


    Public Shared ReadOnly IsPlayFromShownProperty As DependencyProperty = IsPlayFromShownPropertyKey.DependencyProperty


    <Category("Appearance"), Description("Whether there is a mark that lies inside the file")>
    Public Property IsPlayFromShown As Boolean
        Get
            Return CBool(GetValue(IsPlayFromShownProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsPlayFromShownPropertyKey, value)
        End Set
    End Property

#End Region


#Region " IsPlayFromInPlayedPart read-only dependency property "

    Private Shared ReadOnly IsPlayFromInPlayedPartPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsPlayFromInPlayedPart), GetType(Boolean), GetType(PlayFromMarkLane),
        New PropertyMetadata(True))


    Public Shared ReadOnly IsPlayFromInPlayedPartProperty As DependencyProperty = IsPlayFromInPlayedPartPropertyKey.DependencyProperty


    <Category("Appearance"), Description("Whether the mark lies between the start and the stop position; True without a mark")>
    Public Property IsPlayFromInPlayedPart As Boolean
        Get
            Return CBool(GetValue(IsPlayFromInPlayedPartProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsPlayFromInPlayedPartPropertyKey, value)
        End Set
    End Property

#End Region


#Region " IsPlayFromNearEnd read-only dependency property "

    Private Shared ReadOnly IsPlayFromNearEndPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsPlayFromNearEnd), GetType(Boolean), GetType(PlayFromMarkLane),
        New PropertyMetadata(False))


    Public Shared ReadOnly IsPlayFromNearEndProperty As DependencyProperty = IsPlayFromNearEndPropertyKey.DependencyProperty


    <Category("Appearance"), Description("Whether the mark is too near the right end for its pennant, which then points left")>
    Public Property IsPlayFromNearEnd As Boolean
        Get
            Return CBool(GetValue(IsPlayFromNearEndProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsPlayFromNearEndPropertyKey, value)
        End Set
    End Property

#End Region


#Region " Overrides "

    ''' <summary>
    ''' The lane is disabled while the duration is not known.
    ''' </summary>
    Protected Overrides ReadOnly Property IsEnabledCore As Boolean
        Get
            Return MyBase.IsEnabledCore AndAlso Maximum > Minimum
        End Get
    End Property


    Protected Overrides ReadOnly Property CapturesMouseOnDrag As Boolean
        Get
            Return True
        End Get
    End Property


    Protected Overrides Sub OnMaximumChanged(oldMaximum As Double, newMaximum As Double)
        MyBase.OnMaximumChanged(oldMaximum, newMaximum)
        CoerceValue(IsEnabledProperty)
        UpdateMark()
    End Sub


    Protected Overrides Function OnCreateAutomationPeer() As AutomationPeer
        Return New PlayFromMarkLaneAutomationPeer(Me)
    End Function


    ''' <summary>
    ''' Presses over the skipped parts are ignored.
    ''' </summary>
    Protected Overrides Function AcceptsPress(progress As Double) As Boolean
        Return CanSetMarkAt(progress)
    End Function


    ''' <summary>
    ''' The lane has no default value: the right button does nothing.
    ''' </summary>
    Protected Overrides Sub RightButtonPressed()
    End Sub


    ''' <summary>
    ''' Set the mark at the pointer, kept inside the played part while dragging.
    ''' </summary>
    Protected Overrides Sub ProgressValueChanged(progress As Double)
        Dim first = StartPosition.TotalMilliseconds
        Dim last = Maximum - StopPosition.TotalMilliseconds
        If last < first Then Return

        Dim ms = Math.Round(Math.Min(Math.Max(progress, first), last))
        SetCurrentValue(PlayFromPositionProperty, TimeSpan.FromMilliseconds(ms))
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' The pennant turns when the mark comes near the right end.
    ''' </summary>
    Private Sub SizeChangedHandler() Handles Me.SizeChanged
        UpdateMark()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Whether the mark may be put at the given position: the lane is enabled and the position
    ''' lies in the played part.
    ''' </summary>
    Friend Function CanSetMarkAt(milliseconds As Double) As Boolean
        Return IsEnabled AndAlso IsInPlayedPart(milliseconds)
    End Function


    ''' <summary>
    ''' Set the mark as a click at the given position would.
    ''' </summary>
    Friend Sub SetMarkAt(milliseconds As Double)
        ProgressValueChanged(milliseconds)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The shared callback of the three dependency properties: update the mark.
    ''' </summary>
    Private Shared Sub MarkPropertyChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        CType(obj, PlayFromMarkLane).UpdateMark()
    End Sub


    ''' <summary>
    ''' Move the indicator to the mark and update the state properties.
    ''' </summary>
    Private Sub UpdateMark()
        Dim pos = PlayFromPosition
        Dim ms = If(pos.HasValue, pos.Value.TotalMilliseconds, Minimum)

        IsPlayFromShown = pos.HasValue AndAlso Maximum > Minimum AndAlso ms >= Minimum AndAlso ms <= Maximum
        IsPlayFromInPlayedPart = Not pos.HasValue OrElse IsInPlayedPart(ms)
        IsPlayFromNearEnd = IsPlayFromShown AndAlso ActualWidth > 0 AndAlso
            ActualWidth - (ms - Minimum) / (Maximum - Minimum) * ActualWidth < PennantRoom
        Value = ms
    End Sub


    ''' <summary>
    ''' Whether the given position lies in the played part.
    ''' </summary>
    Private Function IsInPlayedPart(milliseconds As Double) As Boolean
        Return milliseconds >= StartPosition.TotalMilliseconds AndAlso
            milliseconds <= Maximum - StopPosition.TotalMilliseconds
    End Function

#End Region

End Class
