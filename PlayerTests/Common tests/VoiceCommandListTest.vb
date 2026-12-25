Imports Common


''' <summary>
''' The texts of the voice commands: the wording of the effect commands.
''' </summary>
<TestClass>
<TestCategory("Voice commands")>
Public Class VoiceCommandListTest

#Region " Tests "

    <TestMethod>
    <DataRow("AddAutoVolumeCommand", "Add volume effect", "Add a volume effect to playlist")>
    <DataRow("AddAutoPanningCommand", "Add panning effect", "Add a panning effect to playlist")>
    Public Sub CommandList_AddEffect_EffectWording(cmdName As String, phrase As String, description As String)
        Dim cmd = CommandList.GetCommandDescription(cmdName)

        Assert.AreEqual(phrase, cmd.DefaultText)
        Assert.AreEqual(description, cmd.Description)
    End Sub


    <TestMethod>
    <DataRow("AddPlaceBeforeCommand", "Place before", "Add new actions before the selected action")>
    <DataRow("AddPlaceAfterCommand", "Place after", "Add new actions after the selected action")>
    <DataRow("AddPlaceEndCommand", "Place at end", "Add new actions at the end of the playlist")>
    <DataRow("AddCommentCommand", "Add comment", "Add comment to playlist")>
    Public Sub CommandList_AddPlace_Wording(cmdName As String, phrase As String, description As String)
        Dim cmd = CommandList.GetCommandDescription(cmdName)

        Assert.AreEqual(phrase, cmd.DefaultText)
        Assert.AreEqual(description, cmd.Description)
    End Sub


    <TestMethod>
    Public Sub CommandList_Texts_NoAutomation()
        For Each appGroup In CommandList.AppCommandList
            For Each appCmd In appGroup
                Assert.IsTrue(appCmd.DefaultText.IndexOf("automation", StringComparison.OrdinalIgnoreCase) < 0,
                              appCmd.CommandName & ": " & appCmd.DefaultText)
                Assert.IsTrue(appCmd.Description.IndexOf("automation", StringComparison.OrdinalIgnoreCase) < 0,
                              appCmd.CommandName & ": " & appCmd.Description)
            Next
        Next
    End Sub

#End Region

End Class
