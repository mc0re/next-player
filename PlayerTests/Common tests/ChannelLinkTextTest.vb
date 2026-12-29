Imports System.Globalization
Imports System.Windows
Imports AudioChannelLibrary
Imports Common
Imports TextChannelLibrary
Imports WpfResources


<TestClass>
<TestCategory("Converters")>
Public Class ChannelLinkTextTest

#Region " Tests "

    <TestMethod>
    <DataRow(3, "Test", "3 Test")>
    <DataRow(3, "", "3")>
    <DataRow(3, Nothing, "3")>
    <DataRow(12, "  ", "12")>
    Public Sub ChannelTextConverter_Format_Ok(number As Integer, description As String, expected As String)
        Assert.AreEqual(expected, ChannelTextConverter.Format(number, description))
    End Sub


    <TestMethod>
    Public Sub ChannelTextConverter_Convert_Ok()
        Dim conv As New ChannelTextConverter()

        Assert.AreEqual("3 Test", conv.Convert(New Object() {3, "Test"}, GetType(String), Nothing, CultureInfo.InvariantCulture))
        Assert.AreEqual("3", conv.Convert(New Object() {3, DependencyProperty.UnsetValue}, GetType(String), Nothing, CultureInfo.InvariantCulture))
        Assert.AreEqual("", conv.Convert(New Object() {DependencyProperty.UnsetValue, "Test"}, GetType(String), Nothing, CultureInfo.InvariantCulture))
    End Sub


    <TestMethod>
    Public Sub ChannelLinkToolTipConverter_NoLink_Ok()
        Assert.AreEqual("Add link: 3 Test to 4 Audio device", ChannelLinkToolTipConverter.GetToolTip(CreateLogical(), CreatePhysical(), Nothing))
    End Sub


    <TestMethod>
    <DataRow(1.0F, "Edit link: 3 Test to 4 Audio device, 100 %")>
    <DataRow(0.5F, "Edit link: 3 Test to 4 Audio device, 50 %")>
    Public Sub ChannelLinkToolTipConverter_AudioLink_Ok(volume As Single, expected As String)
        Dim link As New AudioChannelLink() With {.Volume = volume}

        Assert.AreEqual(expected, ChannelLinkToolTipConverter.GetToolTip(CreateLogical(), CreatePhysical(), link))
    End Sub


    <TestMethod>
    Public Sub ChannelLinkToolTipConverter_DisabledLink_Ok()
        Dim link As New AudioChannelLink() With {.IsEnabled = False}

        Assert.AreEqual("Edit link: 3 Test to 4 Audio device, disabled", ChannelLinkToolTipConverter.GetToolTip(CreateLogical(), CreatePhysical(), link))
    End Sub


    <TestMethod>
    Public Sub ChannelLinkToolTipConverter_TextLink_Ok()
        Dim link As New TextChannelLink()

        Assert.AreEqual("Edit link: 3 Test to 4 Audio device", ChannelLinkToolTipConverter.GetToolTip(CreateLogical(), CreatePhysical(), link))
    End Sub


    <TestMethod>
    Public Sub ChannelLinkToolTipConverter_Convert_MissingChannel_Nothing()
        Dim conv As New ChannelLinkToolTipConverter()
        Dim values = New Object() {Nothing, CreatePhysical(), Nothing, False}

        Assert.IsNull(conv.Convert(values, GetType(String), Nothing, CultureInfo.InvariantCulture))
    End Sub

#End Region


#Region " Utility "

    Private Shared Function CreateLogical() As IChannel
        Return New AudioLogicalChannel() With {.Channel = 3, .Description = "Test"}
    End Function


    Private Shared Function CreatePhysical() As IChannel
        Return New AudioLogicalChannel() With {.Channel = 4, .Description = "Audio device"}
    End Function

#End Region

End Class
