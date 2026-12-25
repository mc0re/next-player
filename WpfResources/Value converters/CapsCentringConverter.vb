Imports System.Globalization
Imports System.Windows.Media


''' <summary>
''' A vertical shift that centres capital letters in the line of a text block (fonts leave more room above the capitals
''' than below the baseline).
''' </summary>
''' <remarks>
''' Values: the font family and the font size of the text block. A missing value gives no shift.
''' </remarks>
Public Class CapsCentringConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length < 2 Then Return Transform.Identity

        Dim family = TryCast(values(0), FontFamily)

        If family Is Nothing OrElse Not TypeOf values(1) Is Double Then Return Transform.Identity

        Dim size = CDbl(values(1))
        Dim capsHeight = New Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).CapsHeight

        Return New TranslateTransform(0, size * (family.LineSpacing / 2 - family.Baseline + capsHeight / 2))
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region

End Class
