Imports AudioChannelLibrary
Imports Common


<TestClass>
<TestCategory("Output mixer")>
Public Class ClippedOutputTest

#Region " Tests "

    <TestMethod>
    <DataRow("", "")>
    <DataRow("A", "'A'")>
    <DataRow("A|B|C", "'A', 'B', 'C'")>
    <DataRow("A|B|C|D", "'A', 'B', 'C', ...")>
    Public Sub ClippedOutput_FormatNames_Ok(names As String, expected As String)
        Dim list = If(names = "", New String() {}, names.Split("|"c))

        Assert.AreEqual(expected, ClippedOutput.FormatNames(list))
    End Sub


    <TestMethod>
    Public Sub ClippedOutput_NoNames_ToStringIsOutput()
        SetupTestIo()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()

        Dim item As New ClippedOutput(New AudioPhysicalChannel() With {.Description = "Left"}, Nothing)

        Assert.AreEqual("Left", item.ToString())
        Assert.AreEqual("", item.ItemText)
    End Sub

#End Region

End Class
