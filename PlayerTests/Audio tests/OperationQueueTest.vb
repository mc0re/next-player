Imports System.Threading
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' The <see cref="OperationQueue"/> on its real thread; every wait is bounded.
''' </summary>
<TestClass>
<TestCategory("Audio manager")>
Public Class OperationQueueTest

#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub OperationQueue_Posts_RunInOrderOnOneBackgroundThread()
        Dim lockObject As New Object()
        Dim values As New List(Of Integer)()
        Dim threadIds As New HashSet(Of Integer)()
        Dim isBackground = False
        Dim done As New ManualResetEventSlim(False)
        Using queue As New OperationQueue("Test operations")
            For i = 0 To 99
                Dim value = i

                queue.Post(Sub()
                               SyncLock lockObject
                                   values.Add(value)
                                   threadIds.Add(Thread.CurrentThread.ManagedThreadId)
                                   isBackground = Thread.CurrentThread.IsBackground
                               End SyncLock
                           End Sub)
            Next

            queue.Post(Sub() done.Set())

            Assert.IsTrue(done.Wait(TimeSpan.FromSeconds(5)))
        End Using

        SyncLock lockObject
            CollectionAssert.AreEqual(Enumerable.Range(0, 100).ToList(), values)
            Assert.AreEqual(1, threadIds.Count)
            Assert.IsFalse(threadIds.Contains(Thread.CurrentThread.ManagedThreadId))
            Assert.IsTrue(isBackground)
        End SyncLock
    End Sub


    <TestMethod>
    Public Sub OperationQueue_OperationThrows_NextRuns()
        Dim done As New ManualResetEventSlim(False)
        Using queue As New OperationQueue("Test operations")
            queue.Post(Sub() Throw New InvalidOperationException("Test"))
            queue.Post(Sub() done.Set())

            Assert.IsTrue(done.Wait(TimeSpan.FromSeconds(5)))
        End Using
    End Sub


    <TestMethod>
    Public Sub OperationQueue_OperationThrows_CountedAsUnexpected()
        Dim errors As New TestUnexpectedErrorReport()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(errors)
        Dim done As New ManualResetEventSlim(False)
        Using queue As New OperationQueue("Test operations")
            queue.Post(Sub() Throw New InvalidOperationException("Test"))
            queue.Post(Sub() done.Set())

            Assert.IsTrue(done.Wait(TimeSpan.FromSeconds(5)))
        End Using

        Assert.AreEqual(NameOf(OperationQueue), errors.Reports.Single().Source)
    End Sub


    <TestMethod>
    Public Sub OperationQueue_Dispose_QueuedRunThenWorkerEnds()
        Dim lockObject As New Object()
        Dim ran As New List(Of String)()
        Dim gate As New ManualResetEventSlim(False)
        Using queue As New OperationQueue("Test operations")
            queue.Post(Sub() gate.Wait(TimeSpan.FromSeconds(5)))
            queue.Post(Sub()
                           SyncLock lockObject
                               ran.Add("queued")
                           End SyncLock
                       End Sub)

            Dim watch = Stopwatch.StartNew()
            queue.Dispose()

            Assert.IsTrue(watch.ElapsedMilliseconds < 1000)

            queue.Post(Sub()
                           SyncLock lockObject
                               ran.Add("late")
                           End SyncLock
                       End Sub)
            gate.Set()

            Assert.IsTrue(queue.WaitUntilEnded(TimeSpan.FromSeconds(5)))
        End Using

        SyncLock lockObject
            CollectionAssert.AreEqual({"queued"}, ran)
        End SyncLock
    End Sub

#End Region

End Class
