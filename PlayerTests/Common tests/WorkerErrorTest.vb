Imports System.Collections.Concurrent
Imports System.Threading
Imports System.Threading.Tasks
Imports Common


''' <summary>
''' Errors on the worker threads: the filter that reports an error once while it repeats, and the background worker
''' pool that goes on after a failing item.
''' </summary>
<TestClass>
<TestCategory("Worker errors")>
Public Class WorkerErrorTest

#Region " Fields "

    Private mLog As TestMessageLog


    Private mErrors As TestUnexpectedErrorReport

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        mErrors = New TestUnexpectedErrorReport()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(mErrors)
    End Sub

#End Region


#Region " Repeated error filter "

    <TestMethod>
    Public Sub RepeatedErrorFilter_SameErrorTwice_SecondNotNew()
        Dim filter As New RepeatedErrorFilter()

        Assert.IsTrue(filter.IsNew(Capture(AddressOf ThrowFirst)))
        Assert.IsFalse(filter.IsNew(Capture(AddressOf ThrowFirst)))
    End Sub


    <TestMethod>
    Public Sub RepeatedErrorFilter_SameErrorAfterForget_New()
        Dim filter As New RepeatedErrorFilter()
        Assert.IsTrue(filter.IsNew(Capture(AddressOf ThrowFirst)))

        filter.Forget()

        Assert.IsTrue(filter.IsNew(Capture(AddressOf ThrowFirst)))
    End Sub


    <TestMethod>
    Public Sub RepeatedErrorFilter_OtherErrorBetween_ReportedAgain()
        Dim filter As New RepeatedErrorFilter()

        Assert.IsTrue(filter.IsNew(Capture(AddressOf ThrowFirst)))
        Assert.IsTrue(filter.IsNew(Capture(AddressOf ThrowSecond)))
        Assert.IsTrue(filter.IsNew(Capture(AddressOf ThrowFirst)))
    End Sub


    <TestMethod>
    Public Sub RepeatedErrorFilter_SameSiteOtherType_New()
        Dim filter As New RepeatedErrorFilter()

        Assert.IsTrue(filter.IsNew(Capture(Sub() ThrowOfType(True))))
        Assert.IsTrue(filter.IsNew(Capture(Sub() ThrowOfType(False))))
    End Sub


    <TestMethod>
    Public Sub IsFatal_OutOfMemory_True()
        Assert.IsTrue(RepeatedErrorFilter.IsFatal(New OutOfMemoryException()))
        Assert.IsTrue(RepeatedErrorFilter.IsFatal(New StackOverflowException()))
    End Sub


    <TestMethod>
    Public Sub IsFatal_InvalidOperation_False()
        Assert.IsFalse(RepeatedErrorFilter.IsFatal(New InvalidOperationException()))
    End Sub


    <TestMethod>
    Public Sub IsFatal_WrappedOutOfMemory_True()
        Assert.IsTrue(RepeatedErrorFilter.IsFatal(New Reflection.TargetInvocationException(New OutOfMemoryException())))
        Assert.IsTrue(RepeatedErrorFilter.IsFatal(
            New AggregateException(New InvalidOperationException("Outer.", New OutOfMemoryException()))))
    End Sub


    <TestMethod>
    Public Sub IsFatal_WrappedInvalidOperation_False()
        Assert.IsFalse(RepeatedErrorFilter.IsFatal(
            New Reflection.TargetInvocationException(New InvalidOperationException())))
    End Sub

#End Region


#Region " Background worker pool "

    <TestMethod>
    Public Sub BackgroundWorkerPool_ItemThrows_NextItemsRun()
        Dim done As New ConcurrentBag(Of Integer)()

        Using pool As New BackgroundWorkerPool(Of Integer)(1, Sub(item, token) Work(item, done))
            For Each item In {1, 2, 3}
                Dim current = item
                pool.QueueWorkItem(item, Function(i) i = current)
            Next

            Assert.IsTrue(SpinWait.SpinUntil(Function() done.Count = 2, 5000))
        End Using

        CollectionAssert.AreEquivalent({2, 3}, done.ToList())
        Assert.AreEqual(1, mLog.FileErrors.Count)
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_ItemThrew_CanBeQueuedAgain()
        Dim done As New ConcurrentBag(Of Integer)()
        Dim attempts = 0

        Using pool As New BackgroundWorkerPool(Of Integer)(
            1,
            Sub(item, token)
                If Interlocked.Increment(attempts) = 1 Then Throw New InvalidOperationException("First attempt fails.")

                done.Add(item)
            End Sub)

            pool.QueueWorkItem(7, Function(i) i = 7)
            Assert.IsTrue(SpinWait.SpinUntil(Function() mLog.FileErrors.Count = 1, 5000))

            pool.QueueWorkItem(7, Function(i) i = 7)

            Assert.IsTrue(SpinWait.SpinUntil(Function() done.Count = 1, 5000))
        End Using
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_ItemThrows_CountedAsUnexpected()
        Using pool As New BackgroundWorkerPool(Of Integer)(
            1, Sub(item, token) Work(item, New ConcurrentBag(Of Integer)()))
            pool.QueueWorkItem(1, Function(i) i = 1)

            Assert.IsTrue(SpinWait.SpinUntil(Function() mErrors.Reports.Count = 1, 5000))
        End Using

        StringAssert.StartsWith(mErrors.Reports.Single().Source, "BackgroundWorkerPool")
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_ItemThrowsNoReportRegistered_NextItemsRun()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(Nothing)
        Dim done As New ConcurrentBag(Of Integer)()

        Using pool As New BackgroundWorkerPool(Of Integer)(1, Sub(item, token) Work(item, done))
            For Each item In {1, 2, 3}
                Dim current = item
                pool.QueueWorkItem(item, Function(i) i = current)
            Next

            Assert.IsTrue(SpinWait.SpinUntil(Function() done.Count = 2, 5000))
        End Using

        CollectionAssert.AreEquivalent({2, 3}, done.ToList())
        Assert.AreEqual(1, mLog.FileErrors.Count)
        Assert.AreEqual(0, mErrors.Reports.Count)
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_OtherItemFinishesFirst_FinishedOneQueuedAgain()
        Dim runs As New ConcurrentBag(Of Integer)()

        Using release As New ManualResetEventSlim(False)
            Using pool As New BackgroundWorkerPool(Of Integer)(
                2,
                Sub(item, token)
                    If item = 1 Then release.Wait(5000)

                    runs.Add(item)
                End Sub)

                pool.QueueWorkItem(1, Function(i) i = 1)
                pool.QueueWorkItem(2, Function(i) i = 2)
                Assert.IsTrue(SpinWait.SpinUntil(Function() runs.Contains(2), 5000))

                ' Item 2 has finished while item 1 still runs: a new request for 2 runs again, one for 1 is a duplicate
                Assert.IsTrue(SpinWait.SpinUntil(
                    Function()
                        pool.QueueWorkItem(2, Function(i) i = 2)
                        Return runs.Where(Function(i) i = 2).Count() = 2
                    End Function, 5000))
                pool.QueueWorkItem(1, Function(i) i = 1)
                release.Set()

                Assert.IsTrue(SpinWait.SpinUntil(Function() runs.Contains(1), 5000))
                Thread.Sleep(200)
            End Using
        End Using

        Assert.AreEqual(1, runs.Where(Function(i) i = 1).Count())
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_ItemsFromTwoThreads_EachQueuedAgainAfterItsEnd()
        Dim runs As New ConcurrentBag(Of Integer)()

        Using pool As New BackgroundWorkerPool(Of Integer)(1, Sub(item, token) runs.Add(item))
            Task.Run(Sub() pool.QueueWorkItem(1, Function(i) i = 1)).Wait()
            Task.Run(Sub() pool.QueueWorkItem(2, Function(i) i = 2)).Wait()
            Assert.IsTrue(SpinWait.SpinUntil(Function() runs.Count = 2, 5000))

            For Each item In {1, 2}
                Dim current = item
                Assert.IsTrue(SpinWait.SpinUntil(
                    Function()
                        pool.QueueWorkItem(current, Function(i) i = current)
                        Return runs.Where(Function(i) i = current).Count() = 2
                    End Function, 5000), $"Item {current}")
            Next
        End Using
    End Sub

#End Region


#Region " Background worker pool at its end "

    <TestMethod>
    Public Sub BackgroundWorkerPool_QueueAfterDispose_Ok()
        Dim done As New ConcurrentBag(Of Integer)()
        Dim pool As New BackgroundWorkerPool(Of Integer)(1, Sub(item, token) done.Add(item))
        pool.Dispose()

        pool.QueueWorkItem(1, Function(i) i = 1)

        Assert.IsFalse(SpinWait.SpinUntil(Function() done.Count > 0, 200))
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_DisposeWhileJobRuns_JobFinishesAndTokenReadable()
        Dim started As New ManualResetEventSlim(False)
        Dim release As New ManualResetEventSlim(False)
        Dim failures As New ConcurrentBag(Of Exception)()
        Dim isFinished = False
        Dim pool As BackgroundWorkerPool(Of Integer) = Nothing
        pool = New BackgroundWorkerPool(Of Integer)(
            1,
            Sub(item, token)
                started.Set()
                release.Wait(5000)

                Try
                    Volatile.Write(isFinished, pool.ShutdownToken.IsCancellationRequested)
                Catch ex As Exception
                    failures.Add(ex)
                End Try
            End Sub)
        pool.QueueWorkItem(1, Function(i) i = 1)
        Assert.IsTrue(started.Wait(5000))

        pool.Dispose()
        release.Set()

        Assert.IsTrue(SpinWait.SpinUntil(Function() Volatile.Read(isFinished) OrElse failures.Any(), 5000))
        Assert.AreEqual(0, failures.Count, String.Join("; ", failures.Select(Function(f) f.Message)))
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_QueueWhileDisposing_Ok()
        Dim pool As New BackgroundWorkerPool(Of Integer)(2, Sub(item, token) Thread.SpinWait(10))
        Dim isRunning As New ManualResetEventSlim(False)
        Dim queueing = Task.Run(
            Sub()
                For i = 1 To 200000
                    pool.QueueWorkItem(i, Function(x) False)

                    If i = 100 Then
                        isRunning.Set()
                    End If
                Next
            End Sub)
        Assert.IsTrue(isRunning.Wait(5000))

        pool.Dispose()

        Assert.IsTrue(queueing.Wait(30000))
        Assert.IsFalse(queueing.IsFaulted)
    End Sub

#End Region


#Region " Bounded file check "

    <TestMethod>
    Public Sub BoundedFileCheck_Answers_Ok()
        Dim check As New BoundedFileCheck(Function(p) p = "here", TimeSpan.FromSeconds(5))

        Assert.AreEqual(True, check.Exists("here"))
        Assert.AreEqual(False, check.Exists("gone"))
    End Sub


    <TestMethod>
    Public Sub BoundedFileCheck_NoAnswerInTime_NotKnown()
        Using release As New ManualResetEventSlim(False)
            Dim check As New BoundedFileCheck(Function(p) release.Wait(5000), TimeSpan.FromMilliseconds(50))

            Assert.IsNull(check.Exists("share"))
            release.Set()
        End Using
    End Sub


    <TestMethod>
    Public Sub BoundedFileCheck_AskedAgainWhileRunning_OneCheck()
        Dim calls = 0

        Using release As New ManualResetEventSlim(False)
            Dim check As New BoundedFileCheck(Function(p)
                                                   Interlocked.Increment(calls)
                                                   Return release.Wait(5000)
                                               End Function, TimeSpan.FromMilliseconds(50))

            check.Exists("share")
            check.Exists("share")
            release.Set()
        End Using

        Assert.AreEqual(1, calls)
    End Sub


    <TestMethod>
    Public Sub BoundedFileCheck_AskedAgainAfterAnswer_CheckedAgain()
        Dim calls = 0
        Dim check As New BoundedFileCheck(Function(p)
                                               Interlocked.Increment(calls)
                                               Return True
                                           End Function, TimeSpan.FromSeconds(5))

        check.Exists("stick")
        check.Exists("stick")

        Assert.AreEqual(2, calls)
    End Sub

#End Region


#Region " Utility "

    Private Shared Sub Work(item As Integer, done As ConcurrentBag(Of Integer))
        If item = 1 Then Throw New InvalidOperationException("Item 1 fails.")

        done.Add(item)
    End Sub


    Private Shared Function Capture(action As Action) As Exception
        Try
            action()
        Catch ex As Exception
            Return ex
        End Try

        Return Nothing
    End Function


    Private Shared Sub ThrowFirst()
        Throw New InvalidOperationException("First.")
    End Sub


    Private Shared Sub ThrowSecond()
        Throw New InvalidOperationException("Second.")
    End Sub


    Private Shared Sub ThrowOfType(isArgument As Boolean)
        If isArgument Then Throw New ArgumentException("Argument.")

        Throw New InvalidOperationException("Operation.")
    End Sub

#End Region

End Class
