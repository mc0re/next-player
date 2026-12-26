Imports System.IO
Imports WpfResources


<TestClass>
<TestCategory("Skins")>
Public Class SkinEditorControlTest

    <TestMethod>
    <DataRow(Nothing, "C:\Skins\Mine.tps", "C:\Skins\Mine.tps")>
    <DataRow("D:\Other.tps", "C:\Skins\Mine.tps", "D:\Other.tps")>
    <DataRow("", "C:\Skins\Mine.tps", Nothing)>
    <DataRow(Nothing, "", Nothing)>
    <DataRow(Nothing, Nothing, Nothing)>
    Public Sub GetSuggestedSkinFile_Cases_Ok(lastFile As String, currentSkinPath As String, expected As String)
        Assert.AreEqual(expected, SkinEditorControl.GetSuggestedSkinFile(lastFile, currentSkinPath))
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
