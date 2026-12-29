Imports System.ComponentModel


''' <summary>
''' A horizontal level bar with a peak hold mark and, in a lane under it, a thin bar of a second figure (the device's).
''' The positions are shares of the bar (0..1). A clip mark shows while <see cref="IsClipped"/> is True.
''' </summary>
Public Class LevelBarControl
    Inherits Control

#Region " Constants "

    Private Const TrackPartName As String = "PART_Track"


    Private Const LevelPartName As String = "PART_Level"


    Private Const HoldPartName As String = "PART_Hold"


    Private Const DevicePartName As String = "PART_Device"

#End Region


#Region " Fields "

    Private WithEvents mTrack As FrameworkElement


    Private mLevelPart As FrameworkElement


    Private mHoldPart As FrameworkElement


    Private mDevicePart As FrameworkElement

#End Region


#Region " Level dependency property "

    Public Shared ReadOnly LevelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Level), GetType(Double), GetType(LevelBarControl),
        New PropertyMetadata(0.0, AddressOf OnPositionChanged))


    <Category("Common Properties"), Description("Level as a share of the bar")>
    Public Property Level As Double
        Get
            Return CDbl(GetValue(LevelProperty))
        End Get
        Set(value As Double)
            SetValue(LevelProperty, value)
        End Set
    End Property

#End Region


#Region " HoldLevel dependency property "

    Public Shared ReadOnly HoldLevelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(HoldLevel), GetType(Double), GetType(LevelBarControl),
        New PropertyMetadata(0.0, AddressOf OnPositionChanged))


    <Category("Common Properties"), Description("Held peak as a share of the bar")>
    Public Property HoldLevel As Double
        Get
            Return CDbl(GetValue(HoldLevelProperty))
        End Get
        Set(value As Double)
            SetValue(HoldLevelProperty, value)
        End Set
    End Property


    Private Shared Sub OnPositionChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
        CType(d, LevelBarControl).UpdateParts()
    End Sub

#End Region


#Region " IsFullScale dependency property "

    Public Shared ReadOnly IsFullScaleProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsFullScale), GetType(Boolean), GetType(LevelBarControl),
        New PropertyMetadata(False))


    <Category("Common Properties"), Description("Whether the held peak is at full scale")>
    Public Property IsFullScale As Boolean
        Get
            Return CBool(GetValue(IsFullScaleProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsFullScaleProperty, value)
        End Set
    End Property

#End Region


#Region " DeviceLevel dependency property "

    Public Shared ReadOnly DeviceLevelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(DeviceLevel), GetType(Double), GetType(LevelBarControl),
        New PropertyMetadata(0.0, AddressOf OnPositionChanged))


    <Category("Common Properties"), Description("Level of the second figure (the device's) as a share of the bar")>
    Public Property DeviceLevel As Double
        Get
            Return CDbl(GetValue(DeviceLevelProperty))
        End Get
        Set(value As Double)
            SetValue(DeviceLevelProperty, value)
        End Set
    End Property

#End Region


#Region " HasDeviceLevel dependency property "

    Public Shared ReadOnly HasDeviceLevelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(HasDeviceLevel), GetType(Boolean), GetType(LevelBarControl),
        New PropertyMetadata(False))


    <Category("Common Properties"), Description("Whether the second figure exists; without it the lane is not shown")>
    Public Property HasDeviceLevel As Boolean
        Get
            Return CBool(GetValue(HasDeviceLevelProperty))
        End Get
        Set(value As Boolean)
            SetValue(HasDeviceLevelProperty, value)
        End Set
    End Property

#End Region


#Region " IsDeviceFullScale dependency property "

    Public Shared ReadOnly IsDeviceFullScaleProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsDeviceFullScale), GetType(Boolean), GetType(LevelBarControl),
        New PropertyMetadata(False))


    <Category("Common Properties"), Description("Whether the second figure's held peak is at full scale")>
    Public Property IsDeviceFullScale As Boolean
        Get
            Return CBool(GetValue(IsDeviceFullScaleProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsDeviceFullScaleProperty, value)
        End Set
    End Property

#End Region


#Region " IsClipped dependency property "

    Public Shared ReadOnly IsClippedProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsClipped), GetType(Boolean), GetType(LevelBarControl),
        New PropertyMetadata(False))


    <Category("Common Properties"), Description("Whether the output clipped; the template shows a clip mark")>
    Public Property IsClipped As Boolean
        Get
            Return CBool(GetValue(IsClippedProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsClippedProperty, value)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Overrides Sub OnApplyTemplate()
        MyBase.OnApplyTemplate()

        mTrack = TryCast(GetTemplateChild(TrackPartName), FrameworkElement)
        mLevelPart = TryCast(GetTemplateChild(LevelPartName), FrameworkElement)
        mHoldPart = TryCast(GetTemplateChild(HoldPartName), FrameworkElement)
        mDevicePart = TryCast(GetTemplateChild(DevicePartName), FrameworkElement)

        UpdateParts()
    End Sub

#End Region


#Region " Event listeners "

    Private Sub TrackSizeChangedHandler() Handles mTrack.SizeChanged
        UpdateParts()
    End Sub

#End Region


#Region " Utility "

    Private Sub UpdateParts()
        If mTrack Is Nothing OrElse mLevelPart Is Nothing OrElse mHoldPart Is Nothing Then Return

        Dim width = mTrack.ActualWidth

        mLevelPart.Width = Limit(Level) * width
        mHoldPart.Width = Limit(HoldLevel) * width

        If mDevicePart IsNot Nothing Then
            mDevicePart.Width = Limit(DeviceLevel) * width
        End If
    End Sub


    Private Shared Function Limit(value As Double) As Double
        If Double.IsNaN(value) Then Return 0

        Return Math.Max(0, Math.Min(1, value))
    End Function

#End Region

End Class
