''' <summary>
''' Convert TimeSpan to String.
''' Format is defined by ConverterParameter. There,
'''  {0} - The value
'''  {1} - Minus if the TimeSpan is negative, nothing otherwise
'''  {2} - Minus if the TimeSpan is negative, plus otherwise
'''  {3} - The whole hours; a format that begins the value with the minutes ({0:mm...}) gets them in front when there are any
''' </summary>
''' <remarks></remarks>
<ValueConversion(GetType(TimeSpan), GetType(String), ParameterType:=GetType(String))>
Public Class TimeSpanFormatConverter
    Implements IValueConverter

#Region " IValueConverter implementation "

    Public Function Convert(value As Object, targetType As Type, parameter As Object, culture As Globalization.CultureInfo) As Object Implements IValueConverter.Convert
        ' An empty TimeSpan? shows as an empty text
        If value Is Nothing Then Return String.Empty

        If Not TypeOf value Is TimeSpan Then
            Throw New ArgumentException("Must be TimeSpan")
        End If

        Dim ts = CType(value, TimeSpan)
        Return TimeSpanToString(ts, parameter)
    End Function


    Public Function ConvertBack(value As Object, targetType As Type, parameter As Object, culture As Globalization.CultureInfo) As Object Implements IValueConverter.ConvertBack
        Dim ts As TimeSpan

        Dim vstr = CStr(value)
        While vstr.Count(Function(c) c = ":"c) < 2
            vstr = "00:" & vstr
        End While

        If TimeSpan.TryParse(vstr, ts) Then
            Return ts
        Else
            Return Binding.DoNothing
        End If
    End Function

#End Region


#Region " Actual conversion "

    Public Shared Function TimeSpanToString(ts As TimeSpan, fmt As Object) As String
        Dim signAlways = If(ts.TotalMilliseconds < 0, "-", "+")
        Dim signNeg = If(ts.TotalMilliseconds < 0, "-", String.Empty)
        Dim hours = CInt(Math.Floor(Math.Abs(ts.TotalHours)))
        Dim fmtStr = If(fmt IsNot Nothing, AddHours(CStr(fmt), hours),
                     If(ts.TotalHours >= 1, "{1}{0:hh\:mm\:ss\.fff}",
                     "{1}{0:mm\:ss\.fff}"))

        Return String.Format(fmtStr, ts, signNeg, signAlways, hours)
    End Function


    ''' <summary>
    ''' A format whose value begins with the minutes gets the whole hours in front of them, when there are any.
    ''' </summary>
    Private Shared Function AddHours(fmt As String, hours As Integer) As String
        If hours < 1 OrElse Not fmt.Contains("{0:mm") Then Return fmt

        Return fmt.Replace("{0:mm", "{3:00}:{0:mm")
    End Function

#End Region

End Class
