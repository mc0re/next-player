Imports System.Globalization


''' <summary>
''' The tool tip of a channel number in the channel tables: "Logical channel 3", "Physical channel 3: ASIO, Focusrite USB
''' ASIO, output 3".
''' </summary>
''' <remarks>
''' Values: the number; for a physical channel also the interface name, the device name and the device channel.
''' Parameter: "Physical" for a physical channel, else logical.
''' </remarks>
Public Class ChannelNumberToolTipConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length = 0 OrElse Not TypeOf values(0) Is Integer Then Return String.Empty

        Dim isPhysical = String.Equals(TryCast(parameter, String), "Physical", StringComparison.OrdinalIgnoreCase)
        Dim interfaceName = If(values.Length > 1, TryCast(values(1), String), Nothing)
        Dim deviceName = If(values.Length > 2, TryCast(values(2), String), Nothing)
        Dim deviceChannel = If(values.Length > 3 AndAlso TypeOf values(3) Is Integer, CInt(values(3)), 0)

        Return Format(isPhysical, CInt(values(0)), interfaceName, deviceName, deviceChannel)
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' "Logical channel 3"; "Physical channel 3" without a device name; else "Physical channel 3: ASIO, Device, output 3".
    ''' </summary>
    Public Shared Function Format(isPhysical As Boolean, number As Integer, interfaceName As String, deviceName As String, deviceChannel As Integer) As String
        Dim numberText = number.ToString(CultureInfo.InvariantCulture)
        If Not isPhysical Then Return $"Logical channel {numberText}"
        If String.IsNullOrWhiteSpace(deviceName) Then Return $"Physical channel {numberText}"

        Dim parts As New List(Of String)()
        If Not String.IsNullOrEmpty(interfaceName) Then parts.Add(interfaceName)

        parts.Add(deviceName)

        If deviceChannel > 0 Then parts.Add("output " & deviceChannel.ToString(CultureInfo.InvariantCulture))

        Return $"Physical channel {numberText}: {String.Join(", ", parts)}"
    End Function

#End Region

End Class
