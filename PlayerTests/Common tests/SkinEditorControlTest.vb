Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows.Media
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


    <TestMethod>
    Public Sub SetDefaultSkinCommand_ReplacingCancelled_NothingDone()
        RunOnSta(
            Sub()
                Dim editor As New SkinEditorControl()
                Dim raised = 0
                AddHandler editor.SkinReplacing,
                    Sub(sender, args)
                        raised += 1
                        args.Cancel = True
                    End Sub

                ' Going on would need an IConfiguration, which the tests do not register
                editor.SetDefaultSkinCommand.Execute(Nothing)

                Assert.AreEqual(1, raised)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub SetDefaultSkinCommand_ReplacingAllowed_GoesOn()
        RunOnSta(
            Sub()
                Dim editor As New SkinEditorControl()
                Dim raised = 0
                AddHandler editor.SkinReplacing, Sub(sender, args) raised += 1

                ' Going on asks InterfaceMapper for the IConfiguration, which the tests do not register
                Assert.ThrowsExactly(Of ArgumentException)(Sub() editor.SetDefaultSkinCommand.Execute(Nothing))
                Assert.AreEqual(1, raised)
            End Sub)
    End Sub


    <TestMethod>
    <DataRow(Nothing, False, False)>
    <DataRow("", False, False)>
    <DataRow("C:\Skins\Mine.tps", False, True)>
    <DataRow("C:\Skins\Mine.tps", True, True)>
    <DataRow("", True, True)>
    <DataRow(Nothing, True, True)>
    Public Sub CanSetDefaultSkin_Cases_Ok(currentSkinPath As String, hasUnsavedChanges As Boolean, expected As Boolean)
        Assert.AreEqual(expected, SkinEditorControl.CanSetDefaultSkin(currentSkinPath, hasUnsavedChanges))
    End Sub


    <TestMethod>
    Public Sub SetDefaultSkinCommand_SkinEditedAndLoaded_CanExecuteChangedRaised()
        RunOnSta(
            Sub()
                Dim skin As New SkinConfiguration()
                Dim editor As New SkinEditorControl() With {.Skin = skin}
                Dim raised = 0
                AddHandler editor.SetDefaultSkinCommand.CanExecuteChanged, Sub(sender, args) raised += 1

                skin.FrameColor = Color.FromRgb(1, 2, 3)
                skin.MainTextColor = Color.FromRgb(4, 5, 6)
                Assert.AreEqual(1, raised)

                skin.LoadDefault()
                Assert.AreEqual(2, raised)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub SetDefaultSkinCommand_SkinReplaced_OldSkinIgnored()
        RunOnSta(
            Sub()
                Dim oldSkin As New SkinConfiguration()
                Dim editor As New SkinEditorControl() With {.Skin = oldSkin}
                editor.Skin = New SkinConfiguration()
                Dim raised = 0
                AddHandler editor.SetDefaultSkinCommand.CanExecuteChanged, Sub(sender, args) raised += 1

                oldSkin.FrameColor = Color.FromRgb(1, 2, 3)
                editor.Skin.FrameColor = Color.FromRgb(1, 2, 3)

                Assert.AreEqual(1, raised)
            End Sub)
    End Sub


#Region " Utility "

    ' WPF elements need an STA thread and the MSTest threads are MTA.
    Private Shared Sub RunOnSta(action As Action)
        Dim failure As Exception = Nothing
        Dim worker As New Thread(
            Sub()
                Try
                    action()
                Catch ex As Exception
                    failure = ex
                End Try
            End Sub)

        worker.SetApartmentState(ApartmentState.STA)
        worker.Start()
        worker.Join()

        If failure IsNot Nothing Then ExceptionDispatchInfo.Capture(failure).Throw()
    End Sub

#End Region

End Class
