Imports System.ComponentModel


''' <summary>
''' Slider to regulate stereo balance.
''' </summary>
<TemplatePart(Name:="PART_Indicator", Type:=GetType(FrameworkElement))>
<TemplatePart(Name:="PART_Track", Type:=GetType(FrameworkElement))>
Public Class BalanceControl
    Inherits PositionedRangeBase

#Region " Constants "

    ''' <summary>
    ''' Half the width of the thumb (the 3 DIP halves of <c>BalanceIndicatorLeft</c> / <c>BalanceIndicatorRight</c>):
    ''' its centre stays this far inside the track's ends.
    ''' </summary>
    Public Const ThumbHalfWidth As Double = 3

#End Region


#Region " Fields "

    ''' <summary>
    ''' The track; the marks are placed along its width.
    ''' </summary>
    Private mTrack As FrameworkElement

#End Region


#Region " ChannelPositions dependency property "

    Public Shared ReadOnly ChannelPositionsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ChannelPositions), GetType(IList(Of Double)), GetType(BalanceControl),
        New FrameworkPropertyMetadata(Nothing, AddressOf ChannelPositionsChanged))


    Private Shared Sub ChannelPositionsChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
        CType(d, BalanceControl).UpdateChannelMarks()
    End Sub


    <Category("Appearance"), Description("Values (as Value) at which a dot is drawn under the track; none when Nothing")>
    Public Property ChannelPositions As IList(Of Double)
        Get
            Return CType(GetValue(ChannelPositionsProperty), IList(Of Double))
        End Get
        Set(newValue As IList(Of Double))
            SetValue(ChannelPositionsProperty, newValue)
        End Set
    End Property

#End Region


#Region " ChannelMarkOffsets read-only dependency property "

    Private Shared ReadOnly ChannelMarkOffsetsPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(ChannelMarkOffsets), GetType(IList(Of Double)), GetType(BalanceControl),
        New PropertyMetadata(Nothing))


    Public Shared ReadOnly ChannelMarkOffsetsProperty As DependencyProperty = ChannelMarkOffsetsPropertyKey.DependencyProperty


    <Category("Appearance"), Description("Distances of the dots from the left end of the track")>
    Public Property ChannelMarkOffsets As IList(Of Double)
        Get
            Return CType(GetValue(ChannelMarkOffsetsProperty), IList(Of Double))
        End Get
        Private Set(newValue As IList(Of Double))
            SetValue(ChannelMarkOffsetsPropertyKey, newValue)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Overrides Sub OnApplyTemplate()
        MyBase.OnApplyTemplate()
        mTrack = TryCast(GetTemplateChild("PART_Track"), FrameworkElement)
        UpdateChannelMarks()
    End Sub

#End Region


#Region " Overrides "

    Protected Overrides ReadOnly Property IndicatorInset As Double
        Get
            Return ThumbHalfWidth
        End Get
    End Property


    Protected Overrides Sub ProgressValueChanged(progress As Double)
        Dim bnd = GetBindingExpression(ValueProperty)
        progress = Math.Round(RangeLimitConverter.Limit(progress, Minimum, Maximum), 2)

        Dim obj = bnd.ResolvedSource
        Dim propName = bnd.ResolvedSourcePropertyName

        If propName Is Nothing Then
            Throw New ArgumentException(
                $"Cannot find property '{bnd.ParentBinding.Path.Path}' in object '{bnd.DataItem}'.")
        End If

        Dim prop = obj.GetType().GetProperty(propName)

        prop.SetValue(obj, Convert.ChangeType(progress, prop.PropertyType))
    End Sub


    Protected Overrides Sub OnMinimumChanged(oldMinimum As Double, newMinimum As Double)
        MyBase.OnMinimumChanged(oldMinimum, newMinimum)
        UpdateChannelMarks()
    End Sub


    Protected Overrides Sub OnMaximumChanged(oldMaximum As Double, newMaximum As Double)
        MyBase.OnMaximumChanged(oldMaximum, newMaximum)
        UpdateChannelMarks()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The distances of the given values from the left end of a track of the given width, where the thumb's centre stands
    ''' for each value; Nothing when there are no values or the range is empty.
    ''' </summary>
    Public Shared Function GetMarkOffsets(positions As IList(Of Double), minimum As Double, maximum As Double, width As Double, Optional inset As Double = 0) As IList(Of Double)
        If positions Is Nothing OrElse maximum <= minimum Then Return Nothing

        Return positions.Select(Function(p) GetIndicatorWidth((p - minimum) / (maximum - minimum), width, inset)).ToArray()
    End Function

#End Region


#Region " Utility "

    Private Sub UpdateChannelMarks() Handles Me.SizeChanged
        ChannelMarkOffsets = If(mTrack Is Nothing, Nothing, GetMarkOffsets(ChannelPositions, Minimum, Maximum, mTrack.ActualWidth, ThumbHalfWidth))
    End Sub

#End Region

End Class
