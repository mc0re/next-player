Imports System.Globalization
Imports WpfResources


<TestClass>
<TestCategory("Converters")>
Public Class ChannelNumberToolTipConverterTest

    <TestMethod>
    <DataRow(False, 3, "ASIO", "Focusrite USB ASIO", 3, "Logical channel 3")>
    <DataRow(True, 3, "ASIO", "Focusrite USB ASIO", 3, "Physical channel 3: ASIO, Focusrite USB ASIO, output 3")>
    <DataRow(True, 2, "WASAPI", Nothing, 1, "Physical channel 2")>
    <DataRow(True, 2, "", "Speakers", 0, "Physical channel 2: Speakers")>
    Public Sub Format_Cases_Ok(isPhysical As Boolean, number As Integer, interfaceName As String, deviceName As String, deviceChannel As Integer, expected As String)
        Assert.AreEqual(expected, ChannelNumberToolTipConverter.Format(isPhysical, number, interfaceName, deviceName, deviceChannel))
    End Sub


    <TestMethod>
    Public Sub Convert_NoNumber_Empty()
        Dim converter As New ChannelNumberToolTipConverter()
        Assert.AreEqual(String.Empty, converter.Convert({Nothing}, GetType(String), Nothing, CultureInfo.InvariantCulture))
    End Sub


    <TestMethod>
    Public Sub Convert_PhysicalParameter_Ok()
        Dim converter As New ChannelNumberToolTipConverter()
        Dim values = New Object() {3, "ASIO", "X", 2}
        Assert.AreEqual("Physical channel 3: ASIO, X, output 2", converter.Convert(values, GetType(String), "Physical", CultureInfo.InvariantCulture))
    End Sub

End Class
