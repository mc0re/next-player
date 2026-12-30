Imports System.Globalization


''' <summary>
''' A sample rate, with the channel count when given: "44100 Hz, 2 channels"; "unknown" for 0.
''' </summary>
Public Class SampleRateTextConverter
    Implements IMultiValueConverter

#Region " Constants "

    ''' <summary>
    ''' The text for a rate that is not known (0).
    ''' </summary>
    Public Const UnknownText As String = "unknown"

#End Region


#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        Dim rate = If(values IsNot Nothing AndAlso values.Length > 0 AndAlso TypeOf values(0) Is Integer, CInt(values(0)), 0)
        Dim channels = If(values IsNot Nothing AndAlso values.Length > 1 AndAlso TypeOf values(1) Is Integer, CInt(values(1)), 0)

        Return Format(rate, channels)
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' "44100 Hz", with ", 1 channel" or ", 2 channels" when the count is known; <see cref="UnknownText"/> for 0.
    ''' </summary>
    Public Shared Function Format(sampleRate As Integer, channelCount As Integer) As String
        If sampleRate <= 0 Then Return UnknownText

        Dim rate = $"{sampleRate.ToString(CultureInfo.InvariantCulture)} Hz"
        If channelCount <= 0 Then Return rate
        If channelCount = 1 Then Return rate & ", 1 channel"

        Return $"{rate}, {channelCount} channels"
    End Function

#End Region

End Class
