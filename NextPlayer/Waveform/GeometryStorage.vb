Imports System.Collections.Concurrent
Imports System.Runtime.InteropServices
Imports Common


Public Class GeometryStorage

#Region " Fields "

    Private mStorage As New ConcurrentDictionary(Of String, BucketList(Of GeometryStorageItem))

#End Region


#Region " API "

    ''' <summary>
    ''' Check geometry cache, return existing geometry if available.
    ''' </summary>
    ''' <returns>True if the figure is up to date, False if update is needed</returns>
    ''' <remarks>
    ''' Any thread; the buckets of a file are used under their own lock.
    ''' If data for the wrong resolution is found, a copy is returned,
    ''' so it can be modified later on, when the right resolution is calculated.
    ''' </remarks>
    Public Function GetFigureFromCache(
        fileName As String, outWidth As Integer, ByRef cacheItem As GeometryStorageItem
    ) As Boolean

        Dim buckets As BucketList(Of GeometryStorageItem) = Nothing

        If Not mStorage.TryGetValue(fileName, buckets) Then
            cacheItem = Nothing
            Return False
        End If

        ' If it is, but the width is wrong, return what we have and mark for update
        SyncLock buckets
            Return buckets.TryGetForWidth(outWidth, cacheItem,
                                          Function(orig) New GeometryStorageItem With {
                                            .Figure = orig.Figure})
        End SyncLock
    End Function


    ''' <summary>
    ''' Add or replace Geometry in the cache.
    ''' </summary>
    ''' <remarks>Report the currently used memory</remarks>
    Public Function AddFigureToCache(fileName As String, outWidth As Integer, fig As PathFigure) As GeometryStorageItem
        Dim buckets = mStorage.GetOrAdd(fileName,
                                       Function(fname) New BucketList(Of GeometryStorageItem) With {
            .FileName = fileName
        })

        Dim item As GeometryStorageItem

        SyncLock buckets
            item = buckets.AddOrUpdate(outWidth,
                Function(orig) New GeometryStorageItem With {
                                            .Figure = orig?.Figure},
                Sub(el) el.Figure = fig)
        End SyncLock

        ReportSize()

        Return item
    End Function


    ''' <summary>
    ''' Whether the figures of the file still hold the item (it was not forgotten since it was handed out).
    ''' </summary>
    Public Function Contains(fileName As String, item As GeometryStorageItem) As Boolean
        Dim buckets As BucketList(Of GeometryStorageItem) = Nothing
        If Not mStorage.TryGetValue(fileName, buckets) Then Return False

        SyncLock buckets
            Return buckets.Contains(item)
        End SyncLock
    End Function


    ''' <summary>
    ''' Forget the figures of the file.
    ''' </summary>
    Public Sub Remove(fileName As String)
        mStorage.TryRemove(fileName, Nothing)
        ReportSize()
    End Sub


    ''' <summary>
    ''' Forget all figures.
    ''' </summary>
    ''' <remarks>Reports the size (0).</remarks>
    Public Sub Clear()
        mStorage.Clear()
        InterfaceMapper.GetImplementation(Of IMessageLog)().LogFigureCacheInfo(0)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Report the currently used memory.
    ''' </summary>
    Private Sub ReportSize()
        ' Dependency properties are used, so it's an estimate
        Static itemSize As Long = Marshal.SizeOf(Of Point)() + Marshal.SizeOf(Of Boolean)() * 2
        Dim sz = mStorage.Values.Sum(Function(f) GetLockedSize(f, itemSize))
        InterfaceMapper.GetImplementation(Of IMessageLog)().LogFigureCacheInfo(sz)
    End Sub


    Private Shared Function GetLockedSize(buckets As BucketList(Of GeometryStorageItem), itemSize As Long) As Long
        SyncLock buckets
            Return buckets.GetSize(Function(b) If(b.Figure Is Nothing, 0, b.Figure.Segments.Count * itemSize))
        End SyncLock
    End Function

#End Region

End Class

