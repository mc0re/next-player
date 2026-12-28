Imports System.Globalization


''' <summary>
''' Passes a number to the control unchanged and limits what the control writes back to
''' <see cref="Minimum"/>..<see cref="Maximum"/>.
''' </summary>
<ValueConversion(GetType(Double), GetType(Double))>
Public Class RangeLimitConverter
    Implements IValueConverter

#Region " Properties "

    Public Property Minimum As Double = Double.NegativeInfinity

    Public Property Maximum As Double = Double.PositiveInfinity

#End Region


#Region " IValueConverter implementation "

    Public Function Convert(value As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IValueConverter.Convert
        Return value
    End Function


    Public Function ConvertBack(value As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IValueConverter.ConvertBack
        If TypeOf value IsNot Double Then Return value

        Return Limit(CDbl(value), Minimum, Maximum)
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' The value, moved to the nearest end of <paramref name="minimum"/>..<paramref name="maximum"/> when outside.
    ''' </summary>
    Public Shared Function Limit(value As Double, minimum As Double, maximum As Double) As Double
        Return Math.Max(minimum, Math.Min(maximum, value))
    End Function

#End Region

End Class
