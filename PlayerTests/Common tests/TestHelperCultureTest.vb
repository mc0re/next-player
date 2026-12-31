Imports System.Globalization
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


<TestClass>
<TestCategory("Output mixer")>
Public Class TestHelperCultureTest

#Region " Init and clean-up "

    Private mCulture As CultureInfo


    <TestInitialize>
    Public Sub InitTest()
        mCulture = Thread.CurrentThread.CurrentCulture
        Thread.CurrentThread.CurrentCulture = New CultureInfo("de-DE")
    End Sub


    <TestCleanup>
    Public Sub CleanTest()
        Thread.CurrentThread.CurrentCulture = mCulture
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub ParseLinkMapping_CommaCulture_PointRead()
        Assert.AreEqual(-0.5F, ParseLinkMapping("++|-0.5").Panning)
    End Sub


    <TestMethod>
    Public Sub TestAudioEnvironmentStorage_CommaCulture_PointRead()
        SetupTestIo()
        Dim storage As New TestAudioEnvironmentStorage("0.8:2.5")

        Dim lnk = storage.GetLinks(storage.LastLogicalChannel).Single().Link

        Assert.AreEqual(0.8F, lnk.Volume, 0.0001F)
        Assert.AreEqual(2.5F, lnk.Delay, 0.0001F)
    End Sub


    <TestMethod>
    Public Sub TestInputStream_CommaCulture_PointRead()
        Dim provider = New TestInputStream(1, "0.5 x 4").ToSampleProvider()
        Dim buffer(3) As Single

        Dim count = provider.Read(buffer, 0, 4)

        Assert.AreEqual(4, count)

        For Each sample In buffer
            Assert.AreEqual(0.5F, sample, 0.0001F)
        Next
    End Sub

#End Region

End Class
