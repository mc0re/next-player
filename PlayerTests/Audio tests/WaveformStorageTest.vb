Imports System.Collections.Concurrent
Imports System.Threading
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer


<TestClass>
<TestCategory("Waveform")>
Public Class WaveformStorageTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mSavedCheck As FileTimestampCheck


    ''' <summary>
    ''' The threads that were asked for a file time.
    ''' </summary>
    Private mTimeThreads As ConcurrentQueue(Of Integer)

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)

        mTimeThreads = New ConcurrentQueue(Of Integer)()
        mSavedCheck = FileTimestampCheck.Default
        FileTimestampCheck.Default = New FileTimestampCheck(AddressOf GetTime, TimeSpan.FromSeconds(5), Function(p) True)

        PlaylistCaches.Clear()
        WaveformStorage.ResetRequestStatistics()
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        FileTimestampCheck.Default = mSavedCheck
        PlaylistCaches.Clear()
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub WaveformStorage_Request_TimeAskedOnWorkerOnly()
        Dim file = GetTestFilePath("Wave sample.wav")
        Dim testThread = Thread.CurrentThread.ManagedThreadId

        WaveformStorage.GetGeometry(file, 300, Dispatcher.CurrentDispatcher)

        Assert.IsFalse(mTimeThreads.Contains(testThread))

        WaitForWorkers()

        Assert.AreEqual(1, mTimeThreads.Count)
        Assert.IsFalse(mTimeThreads.Contains(testThread))
    End Sub


    <TestMethod>
    Public Sub WaveformStorage_RequestsOfOneLoad_TimeAskedOnce()
        Dim file = GetTestFilePath("Wave sample.wav")
        Dim disp = Dispatcher.CurrentDispatcher

        WaveformStorage.GetGeometry(file, 300, disp)
        WaitForWorkers()

        WaveformStorage.GetGeometry(file, 300, disp)
        WaveformStorage.GetGeometry(file, 700, disp)
        WaveformStorage.GetGeometry(file, 1500, disp)
        WaitForWorkers()

        Assert.AreEqual(1, mTimeThreads.Count)
        Assert.IsTrue(WaveformStorage.GetRequestStatistics().Computed >= 2)
    End Sub


    <TestMethod>
    Public Sub WaveformStorage_ClearCache_TimeAskedAgain()
        Dim file = GetTestFilePath("Wave sample.wav")
        Dim disp = Dispatcher.CurrentDispatcher

        WaveformStorage.GetGeometry(file, 300, disp)
        WaitForWorkers()

        WaveformStorage.ClearCache()
        WaveformStorage.GetGeometry(file, 300, disp)
        WaitForWorkers()

        Assert.AreEqual(2, mTimeThreads.Count)
    End Sub


    <TestMethod>
    Public Sub WaveformStorage_Forget_TimeAskedAgainAndComputed()
        Dim file = GetTestFilePath("Wave sample.wav")
        Dim disp = Dispatcher.CurrentDispatcher

        WaveformStorage.GetGeometry(file, 300, disp)
        WaitForWorkers()
        Dim computed = WaveformStorage.GetRequestStatistics().Computed

        WaveformStorage.Forget(file)
        WaveformStorage.GetGeometry(file, 300, disp)
        WaitForWorkers()

        Assert.AreEqual(2, mTimeThreads.Count)
        Assert.AreEqual(computed + 1, WaveformStorage.GetRequestStatistics().Computed)
    End Sub


    <TestMethod>
    Public Sub WaveformStorage_Computed_FigureAndMaxSample()
        Dim file = GetTestFilePath("Wave sample.wav")
        Dim disp = Dispatcher.CurrentDispatcher

        WaveformStorage.GetGeometry(file, 300, disp)
        WaitForWorkers()

        Dim figure = WaveformStorage.GetGeometry(file, 300, disp)

        Assert.IsNotNull(figure)
        Assert.IsTrue(figure.Segments.Count > 2)
        Assert.IsTrue(WaveformStorage.GetMaxSample(file) > 0)
    End Sub


    <TestMethod>
    Public Sub WaveformStorage_ClearedWhileComputing_NothingStored()
        Dim file = GetTestFilePath("Wave sample.wav")

        Using entered As New ManualResetEventSlim(False)
            Using release As New ManualResetEventSlim(False)
                FileTimestampCheck.Default = New FileTimestampCheck(
                    Function(p)
                        entered.Set()
                        release.Wait(5000)
                        Return IO.File.GetLastWriteTime(p)
                    End Function,
                    TimeSpan.FromSeconds(5),
                    Function(p) False)

                WaveformStorage.GetGeometry(file, 300, Dispatcher.CurrentDispatcher)
                Assert.IsTrue(entered.Wait(5000), "The worker did not ask the file time.")

                WaveformStorage.ClearCache()
                release.Set()
                WaitForWorkers()
            End Using
        End Using

        Assert.AreEqual(0, WaveformStorage.GetRequestStatistics().Computed)
        Assert.AreEqual(0, mLog.FileCacheSize)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The file time for <see cref="FileTimestampCheck"/>: notes the asking thread.
    ''' </summary>
    Private Function GetTime(path As String) As Date
        mTimeThreads.Enqueue(Thread.CurrentThread.ManagedThreadId)
        Return IO.File.GetLastWriteTime(path)
    End Function


    Private Shared Sub WaitForWorkers()
        Assert.IsTrue(SpinWait.SpinUntil(Function() WaveformStorage.PendingCount = 0, 10000), "The workers did not finish.")
    End Sub

#End Region

End Class
