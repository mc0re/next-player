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


    <TestMethod>
    Public Sub CommandList_Pause_TwoDefaultPhrases()
        Dim cmd = CommandList.GetCommandDescription("StopCommand")

        Assert.AreEqual("Pause; Stop", cmd.DefaultText)
        Assert.AreEqual("Pause all actions", cmd.Description)
    End Sub


    <TestMethod>
    <DataRow("Stop")>
    <DataRow(" Stop ")>
    Public Sub UpgradePhrase_FormerDefault_NewDefault(stored As String)
        Assert.AreEqual("Pause; Stop", CommandList.UpgradePhrase("StopCommand", stored))
    End Sub


    <TestMethod>
    <DataRow("Halt")>
    <DataRow("Stop; Halt")>
    <DataRow("Pause; Stop")>
    Public Sub UpgradePhrase_UserPhrase_Kept(stored As String)
        Assert.AreEqual(stored, CommandList.UpgradePhrase("StopCommand", stored))
    End Sub


    <TestMethod>
    Public Sub UpgradePhrase_OtherCommand_Kept()
        Assert.AreEqual("Stop", CommandList.UpgradePhrase("PlayNextCommand", "Stop"))
        Assert.AreEqual("Stop", CommandList.UpgradePhrase("NoSuchCommand", "Stop"))
    End Sub


    <TestMethod>
    Public Sub CommandList_DefaultPhrases_NoDuplicates()
        Dim phrases As New List(Of String)()

        For Each appGroup In CommandList.AppCommandList
            For Each appCmd In appGroup
                For Each phrase In VoiceCommandConfigItem.SplitPhrases(appCmd.DefaultText)
                    If phrase <> "" Then phrases.Add(phrase)
                Next
            Next
        Next

        Dim repeated = phrases.GroupBy(Function(p) p, StringComparer.OrdinalIgnoreCase).Where(Function(g) g.Count() > 1).Select(Function(g) g.Key).ToList()

        Assert.AreEqual(0, repeated.Count, String.Join(", ", repeated))
    End Sub

#End Region

End Class
