Imports System.IO
Imports System.Threading
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer
Imports PlayerActions
Imports TextChannelLibrary


''' <summary>
''' Files on a place that does not answer (a network share that is gone): the bounded timestamp check, the paths of a
''' playlist, the load and the waveform. No real network: the check is replaced by one that knows a dead share.
''' </summary>
<TestClass>
<TestCategory("File checks")>
Public Class UnreachableFileTest

#Region " Constants "

    Private Const DeadShare = "\\dead\share"


    Private Shared ReadOnly FileTime As New Date(2024, 2, 11, 13, 14, 42)

#End Region


#Region " Fields "

    Private mSavedCheck As FileTimestampCheck


    Private mCalls As Integer


    Private mLog As TestMessageLog

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        mSavedCheck = FileTimestampCheck.Default
        FileTimestampCheck.Default = New FileTimestampCheck(AddressOf GetTime, TimeSpan.FromSeconds(5), Function(p) True)
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
    End Sub


    <TestCleanup>
    Public Sub Cleanup()
        FileTimestampCheck.Default = mSavedCheck
    End Sub

#End Region


#Region " Timestamp check "

    <TestMethod>
    Public Sub FileTimestampCheck_NetworkAnswers_Time()
        Assert.AreEqual(FileTime, FileTimestampCheck.Default.GetLastWriteTime("\\alive\share\a.mp3"))
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_NoAnswerInTime_NotReachable()
        Using release As New ManualResetEventSlim(False)
            Dim check As New FileTimestampCheck(Function(p)
                                                    release.Wait(5000)
                                                    Return FileTime
                                                End Function, TimeSpan.FromMilliseconds(50), Function(p) True)
            Dim watch = Stopwatch.StartNew()

            Assert.IsNull(check.GetLastWriteTime("\\slow\share\a.mp3"))
            Assert.IsTrue(watch.ElapsedMilliseconds < 2000, $"Waited {watch.ElapsedMilliseconds} ms.")
            release.Set()
        End Using
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_PlaceFailed_NotReachable()
        Assert.IsNull(FileTimestampCheck.Default.GetLastWriteTime(DeadShare & "\a.mp3"))
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_SamePlaceAgain_NotAskedAgain()
        Dim check = FileTimestampCheck.Default
        check.GetLastWriteTime(DeadShare & "\a.mp3")

        Assert.IsNull(check.GetLastWriteTime(DeadShare & "\Sounds\b.mp3"))
        Assert.AreEqual(1, mCalls)
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_OtherPlace_Asked()
        Dim check = FileTimestampCheck.Default
        check.GetLastWriteTime(DeadShare & "\a.mp3")

        Assert.AreEqual(FileTime, check.GetLastWriteTime("\\dead\other\a.mp3"))
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_AfterForget_AskedAgain()
        Dim check = FileTimestampCheck.Default
        check.GetLastWriteTime(DeadShare & "\a.mp3")

        check.Forget()
        check.GetLastWriteTime(DeadShare & "\a.mp3")

        Assert.AreEqual(2, mCalls)
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_ForgetPath_AskedAgain()
        Dim check = FileTimestampCheck.Default
        check.GetLastWriteTime(DeadShare & "\a.mp3")

        check.Forget(DeadShare & "\b.mp3")
        check.GetLastWriteTime(DeadShare & "\a.mp3")

        Assert.AreEqual(2, mCalls)
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_LocalDeviceNotReady_NotReachable()
        Dim check As New FileTimestampCheck(
            Function(p) ThrowIo(Of Date)("The device is not ready."), TimeSpan.FromSeconds(5), Function(p) False)

        Assert.IsNull(check.GetLastWriteTime("E:\a.mp3"))
    End Sub


    <TestMethod>
    <DataRow(True)>
    <DataRow(False)>
    Public Sub FileTimestampCheck_PathTooLong_Throws(isNetwork As Boolean)
        Dim check As New FileTimestampCheck(
            Function(p) ThrowLong(Of Date)(), TimeSpan.FromSeconds(5), Function(p) isNetwork)

        Assert.ThrowsExactly(Of PathTooLongException)(Sub() check.GetLastWriteTime("\\alive\share\a.mp3"))
    End Sub


    <TestMethod>
    Public Sub FileTimestampCheck_NoPermission_Throws()
        Dim check As New FileTimestampCheck(
            Function(p) ThrowDenied(Of Date)(), TimeSpan.FromSeconds(5), Function(p) True)

        Assert.ThrowsExactly(Of UnauthorizedAccessException)(Sub() check.GetLastWriteTime("\\alive\share\a.mp3"))
    End Sub


    <TestMethod>
    <DataRow("\\server\share\Sounds\a.mp3", "\\server\share")>
    <DataRow("C:\Sounds\a.mp3", "C:\")>
    <DataRow("Sounds\a.mp3", Nothing)>
    <DataRow("", Nothing)>
    Public Sub FileTimestampCheck_GetRoot_Ok(path As String, root As String)
        Assert.AreEqual(root, FileTimestampCheck.GetRoot(path))
    End Sub

#End Region


#Region " Paths of a playlist "

    <TestMethod>
    Public Sub FileUtility_RelPathToAbsoluteDeadShare_PathNotReachable()
        Dim modified = Date.MinValue
        Dim isReachable As Boolean

        Dim path = FileUtility.RelPathToAbsolute("a.mp3", DeadShare & "\Sounds", modified, isReachable)

        Assert.AreEqual(DeadShare & "\Sounds\a.mp3", path)
        Assert.IsFalse(isReachable)
        Assert.AreEqual(Date.MinValue, modified)
    End Sub


    <TestMethod>
    Public Sub FileUtility_RelPathToAbsoluteOldShareUri_UncPath()
        Dim modified As Date
        Dim isReachable As Boolean

        Dim path = FileUtility.RelPathToAbsolute("file://alive/share/a b.mp3", "C:\Playlists", modified, isReachable)

        Assert.AreEqual("\\alive\share\a b.mp3", path)
        Assert.IsTrue(isReachable)
        Assert.AreEqual(FileTime, modified)
    End Sub


    <TestMethod>
    <DataRow("\\server\share\a b.mp3", "C:\Playlists", "\\server\share\a b.mp3")>
    <DataRow("\\server\share\Sounds\a.mp3", "\\server\share\Playlists", "../Sounds/a.mp3")>
    <DataRow("C:\Sounds\a b.mp3", "C:\Playlists", "../Sounds/a b.mp3")>
    <DataRow("E:\NonMusic\a b.mp3", "C:\Playlists", "E:/NonMusic/a b.mp3")>
    Public Sub FileUtility_AbsPathToRelative_Ok(absPath As String, rootPath As String, relPath As String)
        Assert.AreEqual(relPath, FileUtility.AbsPathToRelative(absPath, rootPath))
    End Sub


    <TestMethod>
    <DataRow("C:\Sounds\a b.mp3", "C:\Playlists")>
    <DataRow("E:\NonMusic\Звуки НГ\Бой курантов [].mp3", "C:\Playlists\НГ")>
    <DataRow("E:\Music\a#b %20 c.mp3", "C:\Playlists")>
    <DataRow("\\alive\share\a b.mp3", "C:\Playlists")>
    <DataRow("\\alive\share\Sounds\a b.mp3", "\\alive\share\Playlists")>
    Public Sub FileUtility_SaveAndLoad_SamePath(absPath As String, rootPath As String)
        Dim modified As Date
        Dim isReachable As Boolean

        Dim saved = FileUtility.AbsPathToRelative(absPath, rootPath)

        Assert.AreEqual(absPath, FileUtility.RelPathToAbsolute(saved, rootPath, modified, isReachable), $"Saved as '{saved}'.")
    End Sub


    <TestMethod>
    <DataRow("file:///E:/NonMusic/a b.mp3")>
    <DataRow("file:///E:/NonMusic/a%20b.mp3")>
    <DataRow("E:/NonMusic/a b.mp3")>
    <DataRow("E:\NonMusic\a b.mp3")>
    Public Sub FileUtility_RelPathToAbsoluteOtherDrive_LocalPath(relPath As String)
        Dim modified As Date
        Dim isReachable As Boolean

        Dim path = FileUtility.RelPathToAbsolute(relPath, "C:\Playlists", modified, isReachable)

        Assert.AreEqual("E:\NonMusic\a b.mp3", path)
        Assert.IsTrue(isReachable)
    End Sub


    <TestMethod>
    Public Sub FileUtility_RelPathToAbsoluteEmptyRoot_TimeRead()
        Dim modified As Date
        Dim isReachable As Boolean

        Dim path = FileUtility.RelPathToAbsolute("C:\Sounds\a.mp3", String.Empty, modified, isReachable)

        Assert.AreEqual("C:\Sounds\a.mp3", path)
        Assert.IsTrue(isReachable)
        Assert.AreEqual(FileTime, modified)
    End Sub


    <TestMethod>
    Public Sub FileUtility_RelPathToAbsoluteEmptyRootRelative_Unchanged()
        Dim modified As Date
        Dim isReachable As Boolean

        Dim path = FileUtility.RelPathToAbsolute("Sounds\a.mp3", String.Empty, modified, isReachable)

        Assert.AreEqual("Sounds\a.mp3", path)
        Assert.AreEqual(Date.MinValue, modified)
        Assert.AreEqual(0, mCalls)
    End Sub

#End Region


#Region " Items, load and waveform "

    <TestMethod>
    Public Sub PlayerActionFile_AfterLoadDeadShare_FailedAndTold()
        Dim act As New PlayerActionFile() With {
            .FileToPlay = "a.mp3", .FileTimestamp = FileTime, .HasDuration = True, .Duration = TimeSpan.FromSeconds(1)
        }

        act.AfterLoad(DeadShare)

        Assert.IsTrue(act.IsLoadingFailed)
        Assert.AreEqual(FileTime, act.FileTimestamp)
        Assert.IsTrue(act.HasDuration)
        CollectionAssert.AreEqual({"File not reachable: a.mp3"}, mLog.FileErrors)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_AddedWithoutRoot_FileTimeSet()
        Dim act As New PlayerActionFile("C:\Sounds\a.mp3")

        act.AfterLoad(String.Empty)

        Assert.AreEqual(FileTime, act.FileTimestamp)
        Assert.AreEqual("C:\Sounds\a.mp3", act.AbsFileToPlay)
    End Sub


    <TestMethod>
    Public Sub ActionCollection_LoadWithFileOnDeadShare_Loaded()
        SetupLoad()
        Dim fileName = Path.Combine(Path.GetTempPath(), $"dead-share-{Guid.NewGuid():N}.tpl")

        Try
            File.WriteAllText(fileName, CreatePlaylistXml())

            Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

            Assert.IsNotNull(loaded, String.Join("; ", mLog.FileErrors))
            Assert.AreEqual(3, loaded.Items.Count)

            Dim dead = CType(loaded.Items(1), PlayerActionFile)
            Dim alive = CType(loaded.Items(2), PlayerActionFile)
            Assert.AreEqual(DeadShare & "\a b.mp3", dead.AbsFileToPlay)
            Assert.IsTrue(dead.IsLoadingFailed)
            Assert.AreEqual(FileTime, dead.FileTimestamp)
            Assert.AreEqual("Alive", alive.Name)
            Assert.IsFalse(alive.IsLoadingFailed)
            CollectionAssert.AreEqual({"File not reachable: a b.mp3"}, mLog.FileErrors)
            Assert.IsFalse(loaded.IsSaveNeeded)
        Finally
            File.Delete(fileName)
        End Try
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_BeforeSaveOtherShare_UncPath()
        Dim act As New PlayerActionFile() With {.FileToPlay = "a b.mp3"}
        act.AfterLoad(DeadShare)

        act.BeforeSave("C:\Playlists")

        Assert.AreEqual(DeadShare & "\a b.mp3", act.FileToPlay)
    End Sub


    <TestMethod>
    Public Sub WaveformStorage_FileOnDeadShare_NoFigure()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
        PlaylistCaches.Clear()

        Assert.IsNull(WaveformStorage.GetGeometry(DeadShare & "\a.mp3", 300, Dispatcher.CurrentDispatcher))
        Assert.IsTrue(SpinWait.SpinUntil(Function() WaveformStorage.PendingCount = 0, 10000))
        Assert.IsNull(WaveformStorage.GetGeometry(DeadShare & "\a.mp3", 300, Dispatcher.CurrentDispatcher))
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The test's file times: the dead share fails as a network path that is not found, others have <see cref="FileTime"/>.
    ''' </summary>
    Private Function GetTime(path As String) As Date
        Interlocked.Increment(mCalls)
        If IsOnDeadShare(path) Then Throw New IOException("The network path was not found.")

        Return FileTime
    End Function


    Private Shared Function IsOnDeadShare(path As String) As Boolean
        Return path.StartsWith(DeadShare & "\", StringComparison.OrdinalIgnoreCase)
    End Function


    Private Shared Function ThrowIo(Of T)(message As String) As T
        Throw New IOException(message)
    End Function


    Private Shared Function ThrowLong(Of T)() As T
        Throw New PathTooLongException()
    End Function


    Private Shared Function ThrowDenied(Of T)() As T
        Throw New UnauthorizedAccessException()
    End Function


    ''' <summary>
    ''' A comment, a file on the dead share as an older version saved it (a URI), a file beside the playlist whose saved
    ''' timestamp and duration are current.
    ''' </summary>
    Private Shared Function CreatePlaylistXml() As String
        Return "<?xml version=""1.0""?>
<PlayerActionCollection xmlns:xsd=""http://www.w3.org/2001/XMLSchema"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"" xmlns=""http://nextplayer.nikitins.dk"">
  <Items>
    <PlayerAction xsi:type=""PlayerActionComment"">
      <Name>Comment</Name>
    </PlayerAction>
    <PlayerAction xsi:type=""PlayerActionFile"">
      <Name>Dead</Name>
      <HasDuration>true</HasDuration>
      <Duration>1000</Duration>
      <FileToPlay>file://dead/share/a b.mp3</FileToPlay>
      <FileTimestamp>2024-02-11T13:14:42</FileTimestamp>
    </PlayerAction>
    <PlayerAction xsi:type=""PlayerActionFile"">
      <Name>Alive</Name>
      <HasDuration>true</HasDuration>
      <Duration>1000</Duration>
      <FileToPlay>Sounds/b.mp3</FileToPlay>
      <FileTimestamp>2024-02-11T13:14:42</FileTimestamp>
    </PlayerAction>
  </Items>
</PlayerActionCollection>"
    End Function


    ''' <summary>
    ''' What a load needs: the configuration, a silent synthesizer and output interfaces without a device or a window.
    ''' </summary>
    Private Shared Sub SetupLoad()
        InterfaceMapper.SetInstance(Of IConfiguration)(New TestConfiguration())
        InterfaceMapper.SetInstance(Of ISpeechSynthesizer)(New TestSpeechSynthesizer())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetType(Of ITextOutputInterface, RenderTextInterface)()
        SetupTestIo()
    End Sub

#End Region

End Class
