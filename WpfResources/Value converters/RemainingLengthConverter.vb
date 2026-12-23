Imports System.Globalization


''' <summary>
''' The first value minus all the others, at least the parameter (0 without one).
''' </summary>
''' <remarks>Positive infinity (no limit) while a value is not a number, e.g. not resolved yet.</remarks>
Public Class RemainingLengthConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length = 0 OrElse values.Any(Function(v) Not TypeOf v Is Double) Then Return Double.PositiveInfinity

        Dim minimum = 0.0

        If parameter IsNot Nothing Then
            Double.TryParse(parameter.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, minimum)
        End If

        Dim remaining = CDbl(values(0)) - values.Skip(1).Sum(Function(v) CDbl(v))

        Return Math.Max(remaining, minimum)
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region

End Class
