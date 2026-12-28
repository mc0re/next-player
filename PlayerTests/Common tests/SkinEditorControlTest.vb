Imports System.IO
Imports WpfResources


<TestClass>
<TestCategory("Skins")>
Public Class SkinEditorControlTest

#Region " Constants "

    Private Const AppFolder = "C:\Program Files\NexT Player\"

    Private Const UserFolder = "C:\Users\Me\Documents"

#End Region


    <TestMethod>
    <DataRow(Nothing, "C:\Skins\Mine.tps", "C:\Skins\Mine.tps")>
    <DataRow("D:\Other.tps", "C:\Skins\Mine.tps", "D:\Other.tps")>
    <DataRow("", "C:\Skins\Mine.tps", Nothing)>
    <DataRow(Nothing, "", Nothing)>
    <DataRow(Nothing, Nothing, Nothing)>
    <DataRow(Nothing, "C:\Program Files\NexT Player\Resources\Skins\Rainbow.tps", "C:\Users\Me\Documents\Rainbow.tps")>
    <DataRow("C:\PROGRAM FILES\NexT Player\Resources\Skins\Black and white.tps", Nothing, "C:\Users\Me\Documents\Black and white.tps")>
    <DataRow("C:\Program Files\NexT Player Skins\Mine.tps", Nothing, "C:\Program Files\NexT Player Skins\Mine.tps")>
    <DataRow("C:\Program Files\NexT Player\Mine.tps", Nothing, "C:\Users\Me\Documents\Mine.tps")>
    Public Sub GetSuggestedSkinFile_Cases_Ok(lastFile As String, currentSkinPath As String, expected As String)
        Assert.AreEqual(expected, SkinEditorControl.GetSuggestedSkinFile(lastFile, currentSkinPath, AppFolder, UserFolder))
    End Sub


    <TestMethod>
    Public Sub GetSuggestedSkinFile_AppFolderWithoutSeparator_UserFolder()
        Dim result = SkinEditorControl.GetSuggestedSkinFile(Nothing, "C:\Program Files\NexT Player\Rainbow.tps",
                                                            "C:\Program Files\NexT Player", UserFolder)

        Assert.AreEqual("C:\Users\Me\Documents\Rainbow.tps", result)
    End Sub


    <TestMethod>
    Public Sub GetSuggestedSkinFile_NoAppFolder_Unchanged()
        Dim file = "C:\Program Files\NexT Player\Rainbow.tps"

        Assert.AreEqual(file, SkinEditorControl.GetSuggestedSkinFile(file, Nothing, Nothing, UserFolder))
    End Sub


    <TestMethod>
    Public Sub GetSuggestedSkinFile_NoUserFolder_NameOnly()
        Dim result = SkinEditorControl.GetSuggestedSkinFile("C:\Program Files\NexT Player\Rainbow.tps", Nothing,
                                                            AppFolder, Nothing)

        Assert.AreEqual("Rainbow.tps", result)
    End Sub


    <TestMethod>
    Public Sub SuggestFile_ExistingFolder_NameAndFolder()
        Dim folder = Path.GetDirectoryName(Path.Combine(Path.GetTempPath(), "x"))
        Dim dlg As New Microsoft.Win32.SaveFileDialog()

        SkinEditorControl.SuggestFile(dlg, Path.Combine(folder, "Mine.tps"))

        Assert.AreEqual("Mine.tps", dlg.FileName)
        Assert.AreEqual(folder, dlg.InitialDirectory)
    End Sub


    <TestMethod>
    Public Sub SuggestFile_MissingFolder_NameOnly()
        Dim file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "Mine.tps")
        Dim dlg As New Microsoft.Win32.SaveFileDialog()

        SkinEditorControl.SuggestFile(dlg, file)

        Assert.AreEqual("Mine.tps", dlg.FileName)
        Assert.IsTrue(String.IsNullOrEmpty(dlg.InitialDirectory))
    End Sub


    <TestMethod>
    Public Sub SuggestFile_NoFile_Unchanged()
        Dim dlg As New Microsoft.Win32.SaveFileDialog()

        SkinEditorControl.SuggestFile(dlg, Nothing)

        Assert.IsTrue(String.IsNullOrEmpty(dlg.FileName))
        Assert.IsTrue(String.IsNullOrEmpty(dlg.InitialDirectory))
    End Sub

End Class
