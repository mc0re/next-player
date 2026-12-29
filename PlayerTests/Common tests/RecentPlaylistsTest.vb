Imports System.Configuration
Imports System.IO
Imports System.Reflection
Imports System.Threading
Imports NextPlayer


<TestClass>
<TestCategory("Recent playlists")>
Public Class RecentPlaylistsTest

#Region " Constants "

    Private Const PathA = "C:\Shows\A.tpl"


    Private Const PathB = "C:\Shows\B.tpl"


    Private Const PathC = "C:\Shows\C.tpl"


    Private Const PathD = "C:\Shows\D.tpl"


    Private Const PathE = "C:\Shows\E.tpl"

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub Add_TwoPaths_MostRecentFirst()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")

        list.Add(PathA, At(1))
        list.Add(PathB, At(2))

        CollectionAssert.AreEqual({"B", "A"}, Names(list))
        CollectionAssert.AreEquivalent({PathB, PathA}, store.StoredPaths)
    End Sub


    <TestMethod>
    Public Sub Add_SamePathOtherCase_OneEntry()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")

        list.Add("C:\Shows\a.tpl", At(1))
        list.Add("C:\SHOWS\A.TPL", At(2))

        Assert.AreEqual(1, list.Items.Count)
        Assert.AreEqual("C:\SHOWS\A.TPL", list.Items(0).Path)
        Assert.AreEqual(At(2), list.Items(0).LastOpened)
        Assert.AreEqual(1, store.StoredPaths.Count)
    End Sub


    <TestMethod>
    Public Sub Add_RelativePath_FullPath()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")

        Assert.IsTrue(list.Add("x.tpl", At(1)))

        Assert.AreEqual(Path.GetFullPath("x.tpl"), list.Items(0).Path)
    End Sub


    <TestMethod>
    <DataRow("")>
    <DataRow("   ")>
    <DataRow("C:\a|b.tpl")>
    Public Sub Add_InvalidPath_False(path As String)
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")

        Assert.IsFalse(list.Add(path, At(1)))

        Assert.AreEqual(0, list.Items.Count)
        Assert.IsFalse(store.Exists)
    End Sub


    <TestMethod>
    Public Sub Add_BeyondLimit_OldestDropped()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Limit = 3

        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        list.Add(PathD, At(4))

        CollectionAssert.AreEqual({"D", "C", "B"}, Names(list))
        CollectionAssert.AreEquivalent({PathD, PathC, PathB}, store.StoredPaths)
    End Sub


    <TestMethod>
    Public Sub Add_PinnedPath_NotCounted()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Limit = 2

        list.Add(PathA, At(1))
        list.Pin(PathA, True, At(2))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        list.Add(PathD, At(4))

        CollectionAssert.AreEqual({"A", "D", "C"}, Names(list))
    End Sub


    <TestMethod>
    Public Sub Pin_TwoPaths_OnTopInOrderOfPinning()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))

        list.Pin(PathA, True, At(4))
        list.Pin(PathB, True, At(5))

        CollectionAssert.AreEqual({"A", "B", "C"}, Names(list))
        Assert.IsTrue(list.Items(0).IsPinned)
        Assert.IsTrue(list.Items(1).IsPinned)
        Assert.IsFalse(list.Items(2).IsPinned)
    End Sub


    <TestMethod>
    Public Sub Add_PinnedPathAgain_StaysPinned()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Pin(PathA, True, At(2))

        list.Add(PathA, At(3))

        Assert.AreEqual(1, list.Items.Count)
        Assert.IsTrue(list.Items(0).IsPinned)
    End Sub


    <TestMethod>
    Public Sub Pin_EarlierClock_AfterEarlierPins()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))

        list.Pin(PathA, True, At(5))
        list.Pin(PathB, True, At(4))

        CollectionAssert.AreEqual({"A", "B", "C"}, Names(list))
        Assert.IsTrue(list.Items(1).PinnedAt.Value > list.Items(0).PinnedAt.Value)
    End Sub


    <TestMethod>
    Public Sub Pin_PinnedAgain_KeepsPlace()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Pin(PathA, True, At(3))
        list.Pin(PathB, True, At(4))

        list.Pin(PathA, True, At(5))

        CollectionAssert.AreEqual({"A", "B"}, Names(list))
        Assert.AreEqual(At(3), list.Items(0).PinnedAt)
    End Sub


    <TestMethod>
    Public Sub Add_PinnedPathAgain_KeepsPinnedPlace()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        list.Pin(PathA, True, At(4))
        list.Pin(PathB, True, At(5))

        list.Add(PathA, At(6))

        CollectionAssert.AreEqual({"A", "B", "C"}, Names(list))

        list.Add(PathB, At(7))

        CollectionAssert.AreEqual({"A", "B", "C"}, Names(list))
        Assert.AreEqual(At(4), list.Items(0).PinnedAt)
    End Sub


    <TestMethod>
    Public Sub Pin_UnpinnedAndPinnedAgain_EndOfPinned()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        list.Pin(PathA, True, At(4))
        list.Pin(PathB, True, At(5))
        list.Pin(PathC, True, At(6))
        CollectionAssert.AreEqual({"A", "B", "C"}, Names(list))

        list.Pin(PathA, False, At(7))

        Assert.IsNull(list.Items.First(Function(i) i.Name = "A").PinnedAt)
        CollectionAssert.AreEqual({"B", "C", "A"}, Names(list))

        list.Pin(PathA, True, At(8))

        CollectionAssert.AreEqual({"B", "C", "A"}, Names(list))
        Assert.IsTrue(list.Items(0).IsPinned)
        Assert.IsTrue(list.Items(1).IsPinned)
        Assert.IsTrue(list.Items(2).IsPinned)
    End Sub


    <TestMethod>
    Public Sub Pin_Unpinned_KeptUntilNextAdd()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Limit = 2
        list.Add(PathA, At(1))
        list.Pin(PathA, True, At(2))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        Assert.AreEqual(3, list.Items.Count)

        list.Pin(PathA, False, At(4))

        Assert.AreEqual(3, list.Items.Count)

        list.Add(PathD, At(4))

        CollectionAssert.AreEqual({"D", "C"}, Names(list))
    End Sub


    <TestMethod>
    Public Sub Remove_Path_Gone()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))

        list.Remove("C:\shows\a.TPL")

        CollectionAssert.AreEqual({"B"}, Names(list))
        CollectionAssert.AreEqual({PathB}, store.StoredPaths)
    End Sub


    <TestMethod>
    Public Sub CurrentPath_Oldest_ListedFirst()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))

        list.CurrentPath = PathA

        CollectionAssert.AreEqual({"A", "C", "B"}, Names(list))
        Assert.IsTrue(list.Items(0).IsCurrent)
        Assert.AreEqual(0, list.Items(0).Number)
        Assert.AreEqual(1, list.Items(1).Number)
        Assert.AreEqual(2, list.Items(2).Number)
        Assert.AreEqual(2, list.NumberedCount)
    End Sub


    <TestMethod>
    Public Sub CurrentPath_PinnedOthers_CurrentFirst()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Pin(PathB, True, At(3))

        list.CurrentPath = PathA

        CollectionAssert.AreEqual({"A", "B"}, Names(list))
    End Sub


    <TestMethod>
    Public Sub CurrentPath_PinnedCurrent_BackToPinnedPlace()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        list.Pin(PathA, True, At(4))
        list.Pin(PathB, True, At(5))
        list.Add(PathB, At(6))

        list.CurrentPath = PathB

        CollectionAssert.AreEqual({"B", "A", "C"}, Names(list))
        Assert.IsTrue(list.Items(0).IsCurrent)
        Assert.IsTrue(list.Items(0).IsPinned)
        Assert.AreEqual(0, list.Items(0).Number)
        Assert.AreEqual(1, list.Items(1).Number)
        Assert.AreEqual(2, list.Items(2).Number)
        Assert.AreEqual(PathA, list.FindByNumber(1).Path)

        list.Add(PathC, At(7))
        list.CurrentPath = PathC

        CollectionAssert.AreEqual({"C", "A", "B"}, Names(list))
        Assert.AreEqual(PathA, list.FindByNumber(1).Path)
        Assert.AreEqual(PathB, list.FindByNumber(2).Path)
    End Sub


    <TestMethod>
    Public Sub CurrentPath_NotListed_NumbersFromOne()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))

        list.CurrentPath = "C:\Shows\X.tpl"

        Assert.IsFalse(list.Items.Any(Function(i) i.IsCurrent))
        Assert.AreEqual(1, list.Items(0).Number)
        Assert.AreEqual(2, list.Items(1).Number)
        Assert.AreEqual(2, list.NumberedCount)

        list.CurrentPath = ""

        Assert.IsFalse(list.Items.Any(Function(i) i.IsCurrent))
        Assert.AreEqual(1, list.Items(0).Number)
        Assert.AreEqual(2, list.Items(1).Number)
        Assert.AreEqual(2, list.NumberedCount)
    End Sub


    <TestMethod>
    Public Sub Limit_Lowered_OldestDroppedCurrentKept()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        list.Add(PathD, At(4))
        list.Add(PathE, At(5))
        list.CurrentPath = PathA

        list.Limit = 2

        CollectionAssert.AreEqual({"A", "E", "D"}, Names(list))
        CollectionAssert.AreEquivalent({PathA, PathE, PathD}, store.StoredPaths)
    End Sub


    <TestMethod>
    Public Sub Limit_BeforeLoad_NothingTrimmed()
        Dim store As New TestRecentPlaylistStore()
        store.SetStored(
            New RecentPlaylist() With {.Path = PathA, .LastOpened = At(1)},
            New RecentPlaylist() With {.Path = PathB, .LastOpened = At(2)},
            New RecentPlaylist() With {.Path = PathC, .LastOpened = At(3)})
        Dim list As New RecentPlaylists(store)

        list.Limit = 1

        Assert.AreEqual(3, store.StoredPaths.Count)
    End Sub


    <TestMethod>
    <DataRow(0, 1)>
    <DataRow(-5, 1)>
    <DataRow(31, 30)>
    <DataRow(10, 10)>
    Public Sub Limit_OutOfRange_Clamped(value As Integer, expected As Integer)
        Dim list As New RecentPlaylists(New TestRecentPlaylistStore())
        list.Load("")

        list.Limit = value

        Assert.AreEqual(expected, list.Limit)
        Assert.AreEqual(expected, RecentPlaylists.LimitCount(value))
    End Sub


    <TestMethod>
    Public Sub Load_NothingStored_Seeded()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)

        list.Load(PathA)

        CollectionAssert.AreEqual({"A"}, Names(list))
        Assert.IsTrue(store.Exists)
    End Sub


    <TestMethod>
    Public Sub Load_StoredList_NotSeeded()
        Dim store As New TestRecentPlaylistStore()
        store.SetStored(New RecentPlaylist() With {.Path = PathB, .LastOpened = At(1)})
        Dim list As New RecentPlaylists(store)

        list.Load(PathA)

        CollectionAssert.AreEqual({"B"}, Names(list))
    End Sub


    <TestMethod>
    Public Sub Refresh_OtherPlayerAdded_Shown()
        Dim store As New TestRecentPlaylistStore()
        Dim list1 As New RecentPlaylists(store)
        Dim list2 As New RecentPlaylists(store)
        list1.Load("")
        list2.Load("")

        list1.Add(PathA, At(1))

        Assert.AreEqual(0, list2.Items.Count)

        list2.Refresh()

        CollectionAssert.AreEqual({"A"}, Names(list2))
    End Sub


    <TestMethod>
    Public Sub Add_OtherPlayerRemoved_NotBack()
        Dim store As New TestRecentPlaylistStore()
        Dim list1 As New RecentPlaylists(store)
        Dim list2 As New RecentPlaylists(store)
        list1.Load("")
        list2.Load("")
        list1.Add(PathA, At(1))
        list2.Add(PathB, At(2))
        CollectionAssert.AreEqual({"B", "A"}, Names(list2))

        list1.Remove(PathA)
        list2.Add(PathC, At(3))

        CollectionAssert.AreEqual({"C", "B"}, Names(list2))
        Assert.IsFalse(store.StoredPaths.Contains(PathA))
    End Sub


    <TestMethod>
    Public Sub Add_StoreFailing_ShownAnyway()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        store.IsFailing = True

        list.Add(PathB, At(2))

        CollectionAssert.AreEqual({"B", "A"}, Names(list))
        CollectionAssert.AreEqual({PathA}, store.StoredPaths)
    End Sub


    <TestMethod>
    Public Sub Refresh_StoreFailing_KeepsItems()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        store.IsFailing = True

        list.Refresh()

        CollectionAssert.AreEqual({"A"}, Names(list))
    End Sub


    <TestMethod>
    Public Sub Refresh_SamePath_SameObject()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        Dim kept = list.Items(0)
        kept.IsAvailable = False

        list.Refresh()

        Assert.AreSame(kept, list.Items(0))
        Assert.AreEqual(False, kept.IsAvailable)
    End Sub


    <TestMethod>
    Public Sub FindByNumber_Number_Ok()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))
        list.Add(PathC, At(3))
        list.CurrentPath = PathC

        Assert.AreEqual(PathB, list.FindByNumber(1).Path)
        Assert.AreEqual(PathA, list.FindByNumber(2).Path)
        Assert.IsNull(list.FindByNumber(0))
        Assert.IsNull(list.FindByNumber(3))
    End Sub


    <TestMethod>
    Public Sub CheckAvailability_Answers_Set()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Add(PathB, At(2))

        list.CheckAvailability(Function(p) CType(p.EndsWith("A.tpl"), Boolean?)).Wait()

        Assert.AreEqual(True, list.Items.First(Function(i) i.Path = PathA).IsAvailable)
        Assert.AreEqual(False, list.Items.First(Function(i) i.Path = PathB).IsAvailable)
    End Sub


    <TestMethod>
    Public Sub CheckAvailability_CheckThrows_Unknown()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        list.Items(0).IsAvailable = True

        list.CheckAvailability(Function(p) As Boolean?
                                   Throw New IOException()
                               End Function).Wait()

        Assert.IsFalse(list.Items(0).IsAvailable.HasValue)
    End Sub


    <TestMethod>
    Public Sub CheckAvailability_Context_AppliedThere()
        Dim store As New TestRecentPlaylistStore()
        Dim list As New RecentPlaylists(store)
        list.Load("")
        list.Add(PathA, At(1))
        Dim context As New TestSynchronizationContext()
        SynchronizationContext.SetSynchronizationContext(context)

        Try
            list.CheckAvailability(Function(p) CType(True, Boolean?)).Wait()

            Assert.IsFalse(list.Items(0).IsAvailable.HasValue)
            Assert.AreEqual(1, context.Count)

            context.RunAll()

            Assert.AreEqual(True, list.Items(0).IsAvailable)
        Finally
            SynchronizationContext.SetSynchronizationContext(Nothing)
        End Try
    End Sub


    <TestMethod>
    Public Sub LastOpened_LocalTime_StoredAsUtc()
        Dim local As New Date(2026, 12, 1, 12, 0, 0, DateTimeKind.Local)
        Dim entry As New RecentPlaylist() With {.LastOpened = local}

        Assert.AreEqual(DateTimeKind.Utc, entry.LastOpened.Kind)
        Assert.AreEqual(local.ToUniversalTime(), entry.LastOpened)

        Dim unspecified As New Date(2026, 12, 1, 12, 0, 0, DateTimeKind.Unspecified)
        entry.LastOpened = unspecified

        Assert.AreEqual(DateTimeKind.Utc, entry.LastOpened.Kind)
        Assert.AreEqual(unspecified.Ticks, entry.LastOpened.Ticks)
    End Sub


    <TestMethod>
    Public Sub PinnedAt_LocalTime_StoredAsUtc()
        Dim local As New Date(2026, 12, 1, 12, 0, 0, DateTimeKind.Local)
        Dim entry As New RecentPlaylist() With {.PinnedAt = local}

        Assert.AreEqual(DateTimeKind.Utc, entry.PinnedAt.Value.Kind)
        Assert.AreEqual(local.ToUniversalTime(), entry.PinnedAt.Value)
    End Sub


    <TestMethod>
    Public Sub IsPinned_Set_UnknownTimeOrNone()
        Dim entry As New RecentPlaylist()

        entry.IsPinned = True

        Assert.AreEqual(RecentPlaylist.UnknownPinTime, entry.PinnedAt)

        entry.PinnedAt = At(1)
        entry.IsPinned = True

        Assert.AreEqual(At(1), entry.PinnedAt)

        entry.IsPinned = False

        Assert.IsNull(entry.PinnedAt)
    End Sub


    <TestMethod>
    Public Sub Load_UnknownTimePins_CurrentOrderKept()
        Dim store As New TestRecentPlaylistStore()
        store.SetStored(
            New RecentPlaylist() With {.Path = PathA, .LastOpened = At(1), .IsPinned = True},
            New RecentPlaylist() With {.Path = PathB, .LastOpened = At(2), .IsPinned = True},
            New RecentPlaylist() With {.Path = PathC, .LastOpened = At(3)})
        Dim list As New RecentPlaylists(store)

        list.Load("")

        CollectionAssert.AreEqual({"B", "A", "C"}, Names(list))

        list.Pin(PathC, True, At(4))

        CollectionAssert.AreEqual({"B", "A", "C"}, Names(list))

        list.Add(PathA, At(5))

        CollectionAssert.AreEqual({"B", "A", "C"}, Names(list))
        Assert.IsTrue(list.Items(0).IsPinned)
        Assert.IsTrue(list.Items(1).IsPinned)
        Assert.IsTrue(list.Items(2).IsPinned)
        Assert.IsTrue(list.Items(0).PinnedAt.Value < list.Items(1).PinnedAt.Value)
        Assert.IsTrue(list.Items(1).PinnedAt.Value < list.Items(2).PinnedAt.Value)
        Assert.AreEqual(At(4), list.Items(2).PinnedAt)
    End Sub


    <TestMethod>
    Public Sub Pin_TwoPlayers_MergedInOrderOfPinning()
        Dim store As New TestRecentPlaylistStore()
        Dim list1 As New RecentPlaylists(store)
        Dim list2 As New RecentPlaylists(store)
        list1.Load("")
        list2.Load("")
        list1.Add(PathA, At(1))
        list1.Add(PathB, At(2))
        list1.Add(PathC, At(3))
        list1.Pin(PathC, True, At(4))

        list2.Pin(PathA, True, At(5))

        CollectionAssert.AreEqual({"C", "A", "B"}, Names(list2))

        list1.Refresh()

        CollectionAssert.AreEqual({"C", "A", "B"}, Names(list1))
    End Sub


    <TestMethod>
    Public Sub NameAndFolder_Path_Ok()
        Dim entry As New RecentPlaylist() With {.Path = "C:\Shows\Hamlet 2026\Hamlet.tpl"}

        Assert.AreEqual("Hamlet", entry.Name)
        Assert.AreEqual("C:\Shows\Hamlet 2026", entry.Folder)

        entry.Path = Nothing

        Assert.AreEqual("", entry.Name)
        Assert.AreEqual("", entry.Folder)
    End Sub


    <TestMethod>
    Public Sub RecentPlaylistCountSetting_Default_Ten()
        Dim pi = GetType(AppConfiguration).Assembly.GetType("NextPlayer.MySettings").GetProperty("RecentPlaylistCount")

        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(Integer), pi.PropertyType)
        Assert.AreEqual("10", pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function At(minutes As Integer) As Date
        Return New Date(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc).AddMinutes(minutes)
    End Function


    Private Shared Function Names(list As RecentPlaylists) As List(Of String)
        Return list.Items.Select(Function(i) i.Name).ToList()
    End Function

#End Region

End Class
