Imports System.Configuration
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports NextPlayer


<TestClass>
<TestCategory("Recent playlists")>
Public Class RecentPlaylistFileStoreTest

#Region " Fields "

    Private mFolder As String

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Init()
        mFolder = Path.Combine(Path.GetTempPath(), "recent-" & Guid.NewGuid().ToString("N"))
    End Sub


    <TestCleanup>
    Public Sub CleanUp()
        If Directory.Exists(mFolder) Then Directory.Delete(mFolder, True)
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub FileStore_Missing_EmptyNotExists()
        Dim store As New RecentPlaylistFileStore(FilePath())

        Assert.IsFalse(store.Exists)
        Dim entries = store.Read()
        Assert.IsNotNull(entries)
        Assert.AreEqual(0, entries.Count)
    End Sub


    <TestMethod>
    Public Sub FileStore_ChangeThenRead_RoundTrip()
        Dim store As New RecentPlaylistFileStore(FilePath())

        store.Change(Sub(entries) entries.Add(New RecentPlaylist() With {
            .Path = "C:\Shows\A.tpl",
            .LastOpened = At(5),
            .IsPinned = True
        }))

        Dim other As New RecentPlaylistFileStore(FilePath())
        Dim read = other.Read()

        Assert.AreEqual(1, read.Count)
        Assert.AreEqual("C:\Shows\A.tpl", read(0).Path)
        Assert.AreEqual(At(5), read(0).LastOpened)
        Assert.AreEqual(DateTimeKind.Utc, read(0).LastOpened.Kind)
        Assert.IsTrue(read(0).IsPinned)
        Assert.IsTrue(other.Exists)
    End Sub


    <TestMethod>
    Public Sub FileStore_FolderMissing_Created()
        Dim deepPath = Path.Combine(mFolder, "sub", "deeper", RecentPlaylistFileStore.FileName)
        Dim store As New RecentPlaylistFileStore(deepPath)

        Dim result = store.Change(Sub(entries) entries.Add(New RecentPlaylist() With {.Path = "C:\Shows\A.tpl"}))

        Assert.IsNotNull(result)
        Assert.IsTrue(File.Exists(deepPath))
    End Sub


    <TestMethod>
    Public Sub FileStore_TwoPlayers_BothEntriesKept()
        Dim list1 As New RecentPlaylists(New RecentPlaylistFileStore(FilePath()))
        Dim list2 As New RecentPlaylists(New RecentPlaylistFileStore(FilePath()))
        list1.Load("")
        list2.Load("")

        list1.Add("C:\Shows\A.tpl", At(1))
        list2.Add("C:\Shows\B.tpl", At(2))

        Dim paths = New RecentPlaylistFileStore(FilePath()).Read().Select(Function(e) e.Path).ToList()
        CollectionAssert.AreEquivalent({"C:\Shows\A.tpl", "C:\Shows\B.tpl"}, paths)

        list1.Refresh()

        CollectionAssert.AreEqual({"B", "A"}, list1.Items.Select(Function(i) i.Name).ToList())
    End Sub


    <TestMethod>
    Public Sub FileStore_RemovedByOther_NotBack()
        Dim list1 As New RecentPlaylists(New RecentPlaylistFileStore(FilePath()))
        Dim list2 As New RecentPlaylists(New RecentPlaylistFileStore(FilePath()))
        list1.Load("")
        list2.Load("")
        list1.Add("C:\Shows\A.tpl", At(1))
        list2.Add("C:\Shows\B.tpl", At(2))

        list1.Remove("C:\Shows\A.tpl")
        list2.Add("C:\Shows\C.tpl", At(3))

        Dim paths = New RecentPlaylistFileStore(FilePath()).Read().Select(Function(e) e.Path).ToList()
        CollectionAssert.AreEquivalent({"C:\Shows\B.tpl", "C:\Shows\C.tpl"}, paths)
    End Sub


    <TestMethod>
    Public Sub FileStore_LockedShortly_Written()
        Dim store As New RecentPlaylistFileStore(FilePath(), 50, TimeSpan.FromMilliseconds(10))
        store.Change(Sub(entries) entries.Add(New RecentPlaylist() With {.Path = "C:\Shows\A.tpl"}))
        Dim locker As New FileStream(FilePath(), FileMode.Open, FileAccess.ReadWrite, FileShare.None)
        Dim release = Task.Run(Sub()
                                   Thread.Sleep(100)
                                   locker.Dispose()
                               End Sub)

        Try
            Dim result = store.Change(Sub(entries) entries.Add(New RecentPlaylist() With {.Path = "C:\Shows\B.tpl"}))

            Assert.IsNotNull(result)
        Finally
            release.Wait()
            locker.Dispose()
        End Try

        Dim paths = store.Read().Select(Function(e) e.Path).ToList()
        CollectionAssert.Contains(paths, "C:\Shows\B.tpl")
    End Sub


    <TestMethod>
    Public Sub FileStore_LockedTooLong_NothingAndListStillShows()
        Dim store As New RecentPlaylistFileStore(FilePath(), 2, TimeSpan.FromMilliseconds(5))
        store.Change(Sub(entries) entries.Add(New RecentPlaylist() With {.Path = "C:\Shows\X.tpl"}))
        Dim list As New RecentPlaylists(store)
        list.Load("")
        Dim locker As New FileStream(FilePath(), FileMode.Open, FileAccess.ReadWrite, FileShare.None)

        Try
            Dim result = store.Change(Sub(entries) entries.Add(New RecentPlaylist() With {.Path = "C:\Shows\B.tpl"}))

            Assert.IsNull(result)
            Assert.IsNull(store.Read())
            Assert.IsTrue(list.Add("C:\Shows\A.tpl", At(1)))
            Assert.IsTrue(list.Items.Any(Function(i) i.Name = "A"))
        Finally
            locker.Dispose()
        End Try
    End Sub


    <TestMethod>
    Public Sub FileStore_Corrupt_EmptyThenOverwritten()
        Directory.CreateDirectory(mFolder)
        File.WriteAllText(FilePath(), "<RecentPlaylists><RecentPlaylist Path=")
        Dim store As New RecentPlaylistFileStore(FilePath())

        Dim entries = store.Read()

        Assert.IsNotNull(entries)
        Assert.AreEqual(0, entries.Count)

        store.Change(Sub(list) list.Add(New RecentPlaylist() With {.Path = "C:\Shows\A.tpl"}))

        Dim read = New RecentPlaylistFileStore(FilePath()).Read()
        Assert.AreEqual(1, read.Count)
        Assert.AreEqual("C:\Shows\A.tpl", read(0).Path)
    End Sub


    <TestMethod>
    Public Sub FileStore_EmptyFile_Empty()
        Directory.CreateDirectory(mFolder)
        File.WriteAllBytes(FilePath(), New Byte() {})
        Dim store As New RecentPlaylistFileStore(FilePath())

        Dim entries = store.Read()

        Assert.IsNotNull(entries)
        Assert.AreEqual(0, entries.Count)

        Dim result = store.Change(Sub(list) list.Add(New RecentPlaylist() With {.Path = "C:\Shows\A.tpl"}))

        Assert.AreEqual(1, result.Count)
    End Sub


    <TestMethod>
    Public Sub GetDefaultPath_BesideVersionFolder()
        Dim defaultPath = RecentPlaylistFileStore.GetDefaultPath()
        Dim userConfig = System.Configuration.ConfigurationManager.OpenExeConfiguration(
            ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath

        Assert.AreEqual(RecentPlaylistFileStore.FileName, Path.GetFileName(defaultPath))
        Assert.AreEqual(Path.GetDirectoryName(Path.GetDirectoryName(userConfig)), Path.GetDirectoryName(defaultPath))
    End Sub

#End Region


#Region " Utility "

    Private Function FilePath() As String
        Return Path.Combine(mFolder, RecentPlaylistFileStore.FileName)
    End Function


    Private Shared Function At(minutes As Integer) As Date
        Return New Date(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc).AddMinutes(minutes)
    End Function

#End Region

End Class
