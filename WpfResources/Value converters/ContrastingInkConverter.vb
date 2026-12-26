Imports System.Globalization
Imports System.Windows.Media
Imports Common


''' <summary>
''' Of two ink colours, the one that contrasts more with a fill colour (WCAG contrast ratio).
''' </summary>
''' <remarks>
''' Values: the fill, the first ink, the second ink (colours). With the parameter "Round" the fill is judged by the
''' mean of the round button gradient made from it. On a tie the first ink wins; a value that is not a colour gives
''' <see cref="DependencyProperty.UnsetValue"/>.
''' </remarks>
Public Class ContrastingInkConverter
    Implements IMultiValueConverter

#Region " Constants "

    ''' <summary>
    ''' The lightness changes and offsets of the round button gradient (ActionButtonBackgroundBrush in Colors.xaml).
    ''' </summary>
    Private Shared ReadOnly RoundStops As (Change As Double, Offset As Double)() = {(0.0, 0.0), (0.24, 0.7), (0.7, 0.85), (0.0, 1.0)}

#End Region


#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length < 3 Then Return DependencyProperty.UnsetValue
        If Not (TypeOf values(0) Is Color AndAlso TypeOf values(1) Is Color AndAlso TypeOf values(2) Is Color) Then Return DependencyProperty.UnsetValue

        Dim fill = CType(values(0), Color)
        Dim first = CType(values(1), Color)
        Dim second = CType(values(2), Color)

        If String.Equals(TryCast(parameter, String), "Round", StringComparison.OrdinalIgnoreCase) Then
            fill = RoundButtonMean(fill)
        End If

        Return If(ContrastRatio(second, fill) > ContrastRatio(first, fill), second, first)
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' WCAG contrast ratio of two colours, 1 to 21; alpha is ignored.
    ''' </summary>
    Public Shared Function ContrastRatio(a As Color, b As Color) As Double
        Dim la = RelativeLuminance(a)
        Dim lb = RelativeLuminance(b)

        Return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05)
    End Function


    ''' <summary>
    ''' The mean colour of the round button gradient made from <paramref name="fill"/>.
    ''' </summary>
    Public Shared Function RoundButtonMean(fill As Color) As Color
        Dim stops As New GradientStopCollection(RoundStops.Select(Function(s) New GradientStop(ChangeColor(fill, s.Change), s.Offset)))

        Return ColorsAlikeConverter.MeanColor(stops)
    End Function

#End Region


#Region " Utility "

    Private Shared Function RelativeLuminance(clr As Color) As Double
        Return 0.2126 * Linear(clr.R) + 0.7152 * Linear(clr.G) + 0.0722 * Linear(clr.B)
    End Function


    Private Shared Function Linear(channel As Byte) As Double
        Dim c = channel / 255.0

        Return If(c <= 0.03928, c / 12.92, Math.Pow((c + 0.055) / 1.055, 2.4))
    End Function

#End Region

End Class
