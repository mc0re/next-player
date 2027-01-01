Imports System.Globalization
Imports AudioChannelLibrary
Imports PlayerActions


''' <summary>
''' The outputs the voice feedback plays on (<see cref="VoiceFeedbackRoute.GetOutputsText"/>): the values are the feedback
''' channel, the playlist's current environment and its logical audio channels.
''' </summary>
Public Class VoiceFeedbackOutputsConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length < 3 Then Return Nothing

        Dim channelNo = If(TypeOf values(0) Is Integer, CInt(values(0)), 0)
        Dim env = TryCast(values(1), PlaylistEnvironmentConfiguration)
        Dim logical = TryCast(values(2), IEnumerable(Of AudioLogicalChannel))

        Return VoiceFeedbackRoute.GetOutputsText(logical, env?.AudioOutput, channelNo)
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region

End Class
