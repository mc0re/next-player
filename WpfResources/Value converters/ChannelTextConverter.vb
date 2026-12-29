Imports System.Globalization


''' <summary>
''' A channel as the UI names it: "&lt;number&gt; &lt;description&gt;", the number alone when the description is empty.
''' </summary>
Public Class ChannelTextConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length = 0 OrElse Not TypeOf values(0) Is Integer Then Return String.Empty

        Dim description = If(values.Length > 1, TryCast(values(1), String), Nothing)
        Return Format(CInt(values(0)), description)
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' "3 Test"; "3" when the description is empty.
    ''' </summary>
    Public Shared Function Format(number As Integer, description As String) As String
        If String.IsNullOrWhiteSpace(description) Then Return number.ToString(CultureInfo.InvariantCulture)

        Return $"{number.ToString(CultureInfo.InvariantCulture)} {description}"
    End Function

#End Region

End Class
