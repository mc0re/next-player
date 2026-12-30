Imports System.Threading
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer


<TestClass>
<TestCategory("Playlist caches")>
Public Class PlaylistCachesTest

#Region " Fields "

    Private mLog As TestMessageLog

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
        PlaylistCaches.Clear()
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        PlaylistCaches.Clear()
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub PlaylistCaches_SameFileAfterNew_CachedAgain()
        Dim file = GetTestFilePath("Wave sample.wav")
        Dim size = CInt(New IO.FileInfo(file).Length)
        Dim disp = Dispatcher.CurrentDispatcher

        ' The first playlist's row shows the waveform: the file is read into the cache
        WaveformStorage.GetGeometry(file, 300, disp)

        Assert.IsTrue(
            SpinWait.SpinUntil(Function() mLog.FileCacheSize = size AndAlso mLog.FigureCacheSize > 0, 5000),
            "The first playlist's file is not cached.")

        ' New
        PlaylistCaches.Clear()

        Assert.AreEqual(0, mLog.FileCacheSize)
        Assert.AreEqual(0, mLog.SampleCacheSize)
        Assert.AreEqual(0L, mLog.FigureCacheSize)

        ' The playlist loaded next has the same file
        Dim starts = mLog.WaveformWorkStarts
        WaveformStorage.GetGeometry(file, 300, disp)

        Assert.IsTrue(
            SpinWait.SpinUntil(
                Function() mLog.FileCacheSize = size AndAlso mLog.SampleCacheSize > 0 AndAlso mLog.FigureCacheSize > 0, 5000),
            "The file is not cached again.")
        Assert.IsTrue(mLog.WaveformWorkStarts > starts, "Nothing was computed.")
    End Sub


    <TestMethod>
    Public Sub PlaylistCaches_Clear_AllSizesZero()
        Dim file = GetTestFilePath("Wave sample.wav")
        Dim size = CInt(New IO.FileInfo(file).Length)

        WaveformStorage.GetGeometry(file, 300, Dispatcher.CurrentDispatcher)

        Assert.IsTrue(
            SpinWait.SpinUntil(
                Function() mLog.FileCacheSize = size AndAlso mLog.SampleCacheSize > 0 AndAlso mLog.FigureCacheSize > 0, 5000),
            "The file is not cached.")

        PlaylistCaches.Clear()

        Assert.AreEqual(0, mLog.FileCacheSize)
        Assert.AreEqual(0, mLog.SampleCacheSize)
        Assert.AreEqual(0L, mLog.FigureCacheSize)
    End Sub

#End Region

End Class
