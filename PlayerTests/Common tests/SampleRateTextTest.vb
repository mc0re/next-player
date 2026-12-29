Imports System.Globalization
Imports System.Windows
Imports WpfResources


<TestClass>
<TestCategory("Converters")>
Public Class SampleRateTextTest

#Region " Tests "

    <TestMethod>
    <DataRow(48000, 0, "48000 Hz")>
    <DataRow(44100, 2, "44100 Hz, 2 channels")>
    <DataRow(22050, 1, "22050 Hz, 1 channel")>
    <DataRow(0, 2, "unknown")>
    <DataRow(96000, 6, "96000 Hz, 6 channels")>
    Public Sub SampleRateTextConverter_Format_Ok(rate As Integer, channels As Integer, expected As String)
        Assert.AreEqual(expected, SampleRateTextConverter.Format(rate, channels))
    End Sub


    <TestMethod>
    Public Sub SampleRateTextConverter_Convert_Ok()
        Dim conv As New SampleRateTextConverter()

        Assert.AreEqual("48000 Hz", conv.Convert(New Object() {48000}, GetType(String), Nothing, CultureInfo.InvariantCulture))
        Assert.AreEqual("44100 Hz, 2 channels", conv.Convert(New Object() {44100, 2}, GetType(String), Nothing, CultureInfo.InvariantCulture))
        Assert.AreEqual("unknown", conv.Convert(New Object() {DependencyProperty.UnsetValue}, GetType(String), Nothing, CultureInfo.InvariantCulture))
    End Sub

#End Region

End Class
