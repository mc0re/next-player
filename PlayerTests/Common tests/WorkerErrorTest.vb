Imports System.Collections.Concurrent
Imports System.Threading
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

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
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
