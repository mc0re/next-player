Imports System.Threading
Imports AudioChannelLibrary
Imports NAudio.Wave


<TestClass>
<TestCategory("Output mixer")>
Public Class DeviceThreadPriorityTest

    <TestMethod>
    Public Sub DeviceThreadPriority_FirstRead_RaisedAndRestored()
        Dim reader = CreateReader()
        Dim before = 0
        Dim during = 0
        Dim after = 0
        Dim restored As New ManualResetEventSlim(False)
        Dim readDone As New ManualResetEventSlim(False)

        Dim worker As New Thread(
            Sub()
                before = DeviceThreadPriority.GetCurrentPriority()
                Read(reader, 3)
                during = DeviceThreadPriority.GetCurrentPriority()
                readDone.Set()
                restored.Wait()
                Read(reader, 1)
                after = DeviceThreadPriority.GetCurrentPriority()
            End Sub)

        worker.Start()
        Assert.IsTrue(readDone.Wait(5000))
        reader.Restore()
        restored.Set()
        Assert.IsTrue(worker.Join(5000))

        Assert.AreEqual(0, before)
        Assert.IsTrue(during >= 2, $"Priority while reading: {during}")
        Assert.AreEqual(0, after)
        Assert.AreEqual(1, reader.Results.Count, String.Join("; ", reader.Results))
        StringAssert.Contains(reader.Results(0), "raised")
    End Sub


    <TestMethod>
    Public Sub DeviceThreadPriority_HighThread_LeftAlone()
        Dim reader = CreateReader()
        Dim after = ThreadPriority.Normal

        Dim worker As New Thread(
            Sub()
                Read(reader, 2)
                reader.Restore()
                after = Thread.CurrentThread.Priority
            End Sub) With {.Priority = ThreadPriority.Highest}

        worker.Start()
        Assert.IsTrue(worker.Join(5000))

        Assert.AreEqual(ThreadPriority.Highest, after)
        Assert.AreEqual(1, reader.Results.Count, String.Join("; ", reader.Results))
        StringAssert.Contains(reader.Results(0), "left at priority 2")
    End Sub


    <TestMethod>
    Public Sub DeviceThreadPriority_ReadAfterRestore_NotRaised()
        Dim reader = CreateReader()
        Dim during = -1
        reader.Restore()

        Dim worker As New Thread(
            Sub()
                Read(reader, 2)
                during = DeviceThreadPriority.GetCurrentPriority()
            End Sub)

        worker.Start()
        Assert.IsTrue(worker.Join(5000))

        Assert.AreEqual(0, during)
        Assert.AreEqual(0, reader.Results.Count, String.Join("; ", reader.Results))
    End Sub


    <TestMethod>
    Public Sub DeviceThreadPriority_Read_SourceBytes()
        Dim source As New BufferedWaveProvider(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2))
        source.AddSamples({1, 2, 3, 4, 5, 6, 7, 8}, 0, 8)
        Dim reader As New DeviceThreadPriority(source)
        Dim buffer(7) As Byte
        Dim count = 0

        Dim worker As New Thread(Sub() count = reader.Read(buffer, 0, 8))
        worker.Start()
        Assert.IsTrue(worker.Join(5000))
        reader.Restore()

        Assert.AreEqual(8, count)
        CollectionAssert.AreEqual(New Byte() {1, 2, 3, 4, 5, 6, 7, 8}, buffer)
        Assert.AreSame(source.WaveFormat, reader.WaveFormat)
    End Sub


    Private Shared Function CreateReader() As DeviceThreadPriority
        Return New DeviceThreadPriority(New SilenceProvider(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)))
    End Function


    Private Shared Sub Read(reader As DeviceThreadPriority, times As Integer)
        Dim buffer(4 * 2 * 480 - 1) As Byte

        For idx = 1 To times
            reader.Read(buffer, 0, buffer.Length)
        Next
    End Sub

End Class
