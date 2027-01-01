Imports System.Collections.ObjectModel
Imports System.Globalization
Imports AudioChannelLibrary
Imports Common
Imports WpfResources


<TestClass>
<TestCategory("Converters")>
Public Class ClippedOutputsTextTest

#Region " Tests "

    <TestMethod>
    Public Sub ClippedOutputsTextConverter_GetShortText_Ok()
        SetupTestIo()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()

        Assert.AreEqual(Nbsp("Clipped: 2~Left, 4~Sub"),
                        ClippedOutputsTextConverter.GetShortText({NewClipped(2, "Left"), NewClipped(4, "Sub")}))
        Assert.AreEqual("Clipped: 5", ClippedOutputsTextConverter.GetShortText({NewClipped(5, "")}))
        Assert.AreEqual(Nbsp("Clipped: 1~L, 2~R, 3~C, ..."),
                        ClippedOutputsTextConverter.GetShortText({NewClipped(1, "L"), NewClipped(2, "R"), NewClipped(3, "C"), NewClipped(4, "Sub")}))
        Assert.AreEqual(Nbsp("Clipped: 6~Balcony~l..."), ClippedOutputsTextConverter.GetShortText({NewClipped(6, "Balcony left rear")}))
    End Sub


    <TestMethod>
    Public Sub ClippedOutputsTextConverter_GetShortText_Empty_Ok()
        Assert.AreEqual("", ClippedOutputsTextConverter.GetShortText(Nothing))
        Assert.AreEqual("", ClippedOutputsTextConverter.GetShortText(New List(Of ClippedOutput)()))
    End Sub


    <TestMethod>
    <DataRow("Left", "Left")>
    <DataRow("123456789012", "123456789012")>
    <DataRow("1234567890123", "123456789...")>
    <DataRow("Balcony left rear", "Balcony l...")>
    <DataRow(Nothing, Nothing)>
    Public Sub ClippedOutputsTextConverter_Shorten_Ok(description As String, expected As String)
        Assert.AreEqual(expected, ClippedOutputsTextConverter.Shorten(description))
    End Sub


    <TestMethod>
    Public Sub ClippedOutputsTextConverter_GetToolTip_Ok()
        SetupTestIo()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()

        Dim expected = "Clipped physical channels in this show:" & vbCrLf & "  2 Left: 'Thunder', 'Rain'" & vbCrLf & "  4 Sub" & vbCrLf &
            "Lower the volume of what plays on them"

        Assert.AreEqual(expected,
                        ClippedOutputsTextConverter.GetToolTip({NewClipped(2, "Left", "Thunder", "Rain"), NewClipped(4, "Sub")}))
    End Sub


    <TestMethod>
    Public Sub ClippedOutputsTextConverter_GetToolTip_Empty_Nothing()
        Assert.IsNull(ClippedOutputsTextConverter.GetToolTip(Nothing))
        Assert.IsNull(ClippedOutputsTextConverter.GetToolTip(New List(Of ClippedOutput)()))
    End Sub


    <TestMethod>
    Public Sub ClippedOutputsTextConverter_Convert_Ok()
        SetupTestIo()
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()

        Dim conv As New ClippedOutputsTextConverter()
        Dim list As New ReadOnlyCollection(Of ClippedOutput)({NewClipped(2, "Left", "Thunder")})

        Assert.AreEqual(Nbsp("Clipped: 2~Left"), conv.Convert(list, GetType(String), Nothing, CultureInfo.InvariantCulture))
        Assert.AreEqual("Clipped physical channels in this show:" & vbCrLf & "  2 Left: 'Thunder'" & vbCrLf &
                        "Lower the volume of what plays on them",
                        conv.Convert(list, GetType(String), "ToolTip", CultureInfo.InvariantCulture))
        Assert.AreEqual("", conv.Convert(Nothing, GetType(String), Nothing, CultureInfo.InvariantCulture))
    End Sub

#End Region


#Region " Utility "

    Private Shared Function NewClipped(channel As Integer, description As String, ParamArray names As String()) As ClippedOutput
        Return New ClippedOutput(New AudioPhysicalChannel() With {.Channel = channel, .Description = description}, names)
    End Function


    Private Shared Function Nbsp(text As String) As String
        Return text.Replace("~"c, ClippedOutputsTextConverter.NoBreakSpace)
    End Function

#End Region

End Class
