Imports System.Collections.ObjectModel
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks


''' <summary>
''' The playlists loaded or saved lately, for loading one again without the file dialog.
''' </summary>
''' <remarks>
''' UI thread. Each change goes to the store first and the list shows what the store holds afterwards, so entries
''' another player added appear and a removed one does not come back. Order: the open playlist, then the pinned
''' playlists in the order they were pinned, then the others, most recent first. Pinned playlists do not count against
''' <see cref="Limit"/>. Paths are compared ignoring case, after <see cref="Normalize"/>.
''' </remarks>
Public Class RecentPlaylists

#Region " Constants "

    Public Const MinimumLimit = 1


    Public Const MaximumLimit = 30


    Public Const DefaultLimit = 10

#End Region


#Region " Fields "

    Private ReadOnly mStore As IRecentPlaylistStore


    Private ReadOnly mItems As New ObservableCollection(Of RecentPlaylist)()


    ''' <summary>
    ''' Whether <see cref="Load"/> has run; before it a lower limit trims nothing on the store.
    ''' </summary>
    Private mIsLoaded As Boolean

#End Region


#Region " Items read-only property "

    Private ReadOnly mReadOnlyItems As New ReadOnlyObservableCollection(Of RecentPlaylist)(mItems)


    ''' <summary>
    ''' The recent playlists in the order they are shown.
    ''' </summary>
    Public ReadOnly Property Items As ReadOnlyObservableCollection(Of RecentPlaylist)
        Get
            Return mReadOnlyItems
        End Get
    End Property

#End Region


#Region " Limit property "

    Private mLimit As Integer = DefaultLimit


    ''' <summary>
    ''' How many playlists that are not pinned are kept (<see cref="MinimumLimit"/> to <see cref="MaximumLimit"/>).
    ''' </summary>
    ''' <remarks>A lower limit drops the oldest ones from the store at once (not the open playlist).</remarks>
    Public Property Limit As Integer
        Get
            Return mLimit
        End Get
        Set(value As Integer)
            Dim newLimit = LimitCount(value)
            If newLimit = mLimit Then Return

            Dim isLower = newLimit < mLimit
            mLimit = newLimit

            If isLower AndAlso mIsLoaded Then
                Dim keep = mCurrentPath
                ApplyChange(Sub(entries) TrimEntries(entries, newLimit, keep))
            End If
        End Set
    End Property

#End Region


#Region " CurrentPath property "

    Private mCurrentPath As String


    ''' <summary>
    ''' The open playlist: shown first and marked <see cref="RecentPlaylist.IsCurrent"/>; empty for none.
    ''' </summary>
    Public Property CurrentPath As String
        Get
            Return mCurrentPath
        End Get
        Set(value As String)
            mCurrentPath = Normalize(value)
            Show(mItems.ToList())
        End Set
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' The highest <see cref="RecentPlaylist.Number"/>: the number of playlists that can be loaded by number.
    ''' </summary>
    Public ReadOnly Property NumberedCount As Integer
        Get
            Return mItems.Where(Function(i) i.Number > 0).Count()
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New(store As IRecentPlaylistStore)
        mStore = store
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Read the list for the first time; when nothing was ever stored, start it with <paramref name="seedPath"/>.
    ''' </summary>
    ''' <param name="seedPath">The playlist opened last before the list existed; empty for none</param>
    Public Sub Load(seedPath As String)
        mIsLoaded = True
        Dim seed = Normalize(seedPath)

        If Not mStore.Exists AndAlso seed IsNot Nothing Then
            Dim time = Date.UtcNow
            ApplyChange(Sub(entries) AddEntry(entries, seed, time))
            Return
        End If

        Refresh()
    End Sub


    ''' <summary>
    ''' Show what the store holds now (another player may have changed it).
    ''' </summary>
    Public Sub Refresh()
        Dim entries = mStore.Read()
        If entries Is Nothing Then Return

        Show(entries)
    End Sub


    ''' <summary>
    ''' Put the playlist on top of the others, as loaded or saved at <paramref name="time"/>; a pin is kept. The oldest
    ''' playlist that is not pinned goes when there are more than <see cref="Limit"/>.
    ''' </summary>
    ''' <returns>False for a path that is not a valid path</returns>
    Public Function Add(path As String, time As Date) As Boolean
        Dim fullPath = Normalize(path)
        If fullPath Is Nothing Then Return False

        Dim maxCount = mLimit
        Dim keep = mCurrentPath
        ApplyChange(Sub(entries)
                        AddEntry(entries, fullPath, time)
                        TrimEntries(entries, maxCount, keep)
                    End Sub)

        Return True
    End Function


    ''' <summary>
    ''' Take the playlist out of the list; the file is not touched.
    ''' </summary>
    Public Sub Remove(path As String)
        Dim fullPath = Normalize(path)
        If fullPath Is Nothing Then Return

        ApplyChange(Sub(entries) entries.RemoveAll(Function(e) IsSamePath(e.Path, fullPath)))
    End Sub


    ''' <summary>
    ''' Pin the playlist at <paramref name="time"/> (it goes below the playlists pinned before, stays at the top and does
    ''' not count against the limit) or unpin it. Pinning a pinned playlist keeps its place.
    ''' </summary>
    ''' <remarks>An unpinned playlist stays until the next <see cref="Add"/> trims the list.</remarks>
    Public Sub Pin(path As String, isPinned As Boolean, time As Date)
        Dim fullPath = Normalize(path)
        If fullPath Is Nothing Then Return

        ApplyChange(Sub(entries) PinEntries(entries, fullPath, isPinned, time))
    End Sub


    ''' <summary>
    ''' The playlist shown with the number, Nothing when there is none.
    ''' </summary>
    Public Function FindByNumber(number As Integer) As RecentPlaylist
        If number <= 0 Then Return Nothing

        Return mItems.FirstOrDefault(Function(i) i.Number = number)
    End Function


    ''' <summary>
    ''' Look for the files of all playlists away from the calling thread; each answer sets
    ''' <see cref="RecentPlaylist.IsAvailable"/> on the calling thread's synchronization context (or on the pool
    ''' thread when there is none).
    ''' </summary>
    ''' <param name="check">Whether the file exists; Nothing when the path does not answer in time. May block.</param>
    ''' <returns>Completes when every answer has been passed on</returns>
    Public Function CheckAvailability(check As Func(Of String, Boolean?)) As Task
        Dim context = SynchronizationContext.Current
        Dim checks = mItems.Select(Function(item) CheckOne(item, check, context)).ToArray()

        Return Task.WhenAll(checks)
    End Function


    ''' <summary>
    ''' The full path of a playlist, without looking at the disk; Nothing for an empty or invalid path.
    ''' </summary>
    Public Shared Function Normalize(path As String) As String
        If String.IsNullOrWhiteSpace(path) Then Return Nothing

        Try
            Return IO.Path.GetFullPath(path.Trim())
        Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is NotSupportedException OrElse
                                   TypeOf ex Is PathTooLongException OrElse TypeOf ex Is Security.SecurityException
            Return Nothing
        End Try
    End Function


    ''' <summary>
    ''' The count brought into <see cref="MinimumLimit"/> to <see cref="MaximumLimit"/>.
    ''' </summary>
    Public Shared Function LimitCount(count As Integer) As Integer
        Return Math.Max(MinimumLimit, Math.Min(MaximumLimit, count))
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Apply the change to the store and show the result; when the store cannot be changed, apply it to a copy of what
    ''' is shown, so the operator sees it (it is then lost at the end of the session). Pins of unknown time get their
    ''' times first (<see cref="TimeUnknownPins"/>).
    ''' </summary>
    Private Sub ApplyChange(change As Action(Of List(Of RecentPlaylist)))
        Dim timedChange = Sub(changed As List(Of RecentPlaylist))
                              TimeUnknownPins(changed)
                              change(changed)
                          End Sub
        Dim entries = mStore.Change(timedChange)

        If entries Is Nothing Then
            entries = mItems.Select(Function(i) i.CloneStored()).ToList()
            timedChange(entries)
        End If

        Show(entries)
    End Sub


    ''' <summary>
    ''' Show the entries in their order, keeping the shown objects of the same paths (and what was found about their
    ''' files); set <see cref="RecentPlaylist.IsCurrent"/> and the numbers.
    ''' </summary>
    Private Sub Show(entries As IEnumerable(Of RecentPlaylist))
        Dim current = mCurrentPath
        Dim ordered = entries.
            Where(Function(e) Not String.IsNullOrWhiteSpace(e.Path)).
            OrderByDescending(Function(e) IsSamePath(e.Path, current)).
            ThenByDescending(Function(e) e.IsPinned).
            ThenBy(Function(e) If(e.PinnedAt, Date.MaxValue)).
            ThenByDescending(Function(e) e.LastOpened).
            GroupBy(Function(e) e.Path, StringComparer.OrdinalIgnoreCase).
            Select(Function(g) g.First()).
            ToList()

        For idx = 0 To ordered.Count - 1
            Dim entry = ordered(idx)
            Dim item = mItems.FirstOrDefault(Function(i) IsSamePath(i.Path, entry.Path))

            If item Is Nothing Then
                item = entry
            ElseIf item IsNot entry Then
                item.Path = entry.Path
                item.LastOpened = entry.LastOpened
                item.PinnedAt = entry.PinnedAt
            End If

            Dim oldIdx = mItems.IndexOf(item)

            If oldIdx < 0 Then
                mItems.Insert(idx, item)
            ElseIf oldIdx <> idx Then
                mItems.Move(oldIdx, idx)
            End If
        Next

        While mItems.Count > ordered.Count
            mItems.RemoveAt(mItems.Count - 1)
        End While

        Dim number = 0

        For Each item In mItems
            item.IsCurrent = IsSamePath(item.Path, current)
            number = If(item.IsCurrent, number, number + 1)
            item.Number = If(item.IsCurrent, 0, number)
        Next
    End Sub


    ''' <summary>
    ''' Put the path on top as loaded at the time, keeping its pin and pin time.
    ''' </summary>
    Private Shared Sub AddEntry(entries As List(Of RecentPlaylist), path As String, time As Date)
        Dim pinnedAt = entries.
            Where(Function(e) IsSamePath(e.Path, path) AndAlso e.IsPinned).
            Select(Function(e) e.PinnedAt).
            FirstOrDefault()

        entries.RemoveAll(Function(e) IsSamePath(e.Path, path))
        entries.Insert(0, New RecentPlaylist() With {
            .Path = path,
            .LastOpened = time,
            .PinnedAt = pinnedAt
        })
    End Sub


    ''' <summary>
    ''' Drop the oldest playlists that are not pinned beyond the limit; <paramref name="keepPath"/> stays.
    ''' </summary>
    Private Shared Sub TrimEntries(entries As List(Of RecentPlaylist), maxCount As Integer, keepPath As String)
        Dim dropped = entries.
            Where(Function(e) Not e.IsPinned).
            OrderByDescending(Function(e) e.LastOpened).
            Skip(maxCount).
            Where(Function(e) Not IsSamePath(e.Path, keepPath)).
            ToList()

        entries.RemoveAll(Function(e) dropped.Contains(e))
    End Sub


    ''' <summary>
    ''' Pin the path's entries after the last other pin (at the time, or just after a later pin) or unpin them; a pinned
    ''' entry keeps its time.
    ''' </summary>
    Private Shared Sub PinEntries(entries As List(Of RecentPlaylist), path As String, isPinned As Boolean, time As Date)
        Dim lastPin = entries.
            Where(Function(e) e.IsPinned AndAlso Not IsSamePath(e.Path, path)).
            Select(Function(e) e.PinnedAt.Value).
            DefaultIfEmpty(RecentPlaylist.UnknownPinTime).
            Max()
        Dim utcTime = RecentPlaylist.ToUtc(time)
        Dim pinTime = If(utcTime > lastPin, utcTime, lastPin.AddTicks(1))

        For Each entry In entries.Where(Function(e) IsSamePath(e.Path, path))
            If Not isPinned Then
                entry.PinnedAt = Nothing
            ElseIf Not entry.IsPinned Then
                entry.PinnedAt = pinTime
            End If
        Next
    End Sub


    ''' <summary>
    ''' Give the pins of unknown time (a list written before pin times were kept) times before every other pin, in the
    ''' order they are shown (most recent first), so that loading one again does not move it.
    ''' </summary>
    Private Shared Sub TimeUnknownPins(entries As List(Of RecentPlaylist))
        Dim unknown = entries.
            Where(Function(e) e.IsPinned AndAlso e.PinnedAt.Value = RecentPlaylist.UnknownPinTime).
            OrderByDescending(Function(e) e.LastOpened).
            ToList()

        For idx = 0 To unknown.Count - 1
            unknown(idx).PinnedAt = RecentPlaylist.UnknownPinTime.AddTicks(idx + 1)
        Next
    End Sub


    Private Shared Function IsSamePath(path1 As String, path2 As String) As Boolean
        If path1 Is Nothing OrElse path2 Is Nothing Then Return False

        Return String.Equals(path1, path2, StringComparison.OrdinalIgnoreCase)
    End Function


    ''' <summary>
    ''' Look for the file of one playlist on a pool thread and pass the answer on.
    ''' </summary>
    Private Shared Function CheckOne(item As RecentPlaylist, check As Func(Of String, Boolean?),
                                     context As SynchronizationContext) As Task
        Dim path = item.Path

        Return Task.Run(Function() check(path)).ContinueWith(
            Sub(t)
                Dim result = If(t.Exception Is Nothing, t.Result, Nothing)

                If context Is Nothing Then
                    item.IsAvailable = result
                Else
                    context.Post(Sub() item.IsAvailable = result, Nothing)
                End If
            End Sub)
    End Function

#End Region

End Class
