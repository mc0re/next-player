Imports System.Threading
Imports Common


''' <summary>
''' The count of the work items that wait or run in the background worker pools.
''' </summary>
<TestClass>
<TestCategory("Worker errors")>
Public Class BackgroundWorkCountTest

#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub BackgroundWorkerPool_ItemsWaiting_PendingCounted()
        Using release As New ManualResetEventSlim(False)
            Dim pool As New BackgroundWorkerPool(Of Integer)(1, Sub(item, token) release.Wait(5000))

            Try
                For n = 1 To 3
                    Dim id = n
                    pool.QueueWorkItem(id, Function(i) i = id)
                Next

                Assert.AreEqual(3, pool.PendingCount)
                Assert.IsTrue(BackgroundWork.PendingCount >= 3)

                release.Set()

                Assert.IsTrue(SpinWait.SpinUntil(Function() pool.PendingCount = 0, 5000))
            Finally
                pool.Dispose()
            End Try
        End Using
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_SameItemTwice_CountedOnce()
        Using release As New ManualResetEventSlim(False)
            Dim pool As New BackgroundWorkerPool(Of Integer)(1, Sub(item, token) release.Wait(5000))

            Try
                pool.QueueWorkItem(1, Function(i) i = 1)
                pool.QueueWorkItem(1, Function(i) i = 1)

                Assert.AreEqual(1, pool.PendingCount)

                release.Set()

                ' The item ends before the event is disposed
                Assert.IsTrue(SpinWait.SpinUntil(Function() pool.PendingCount = 0, 5000))
            Finally
                pool.Dispose()
            End Try
        End Using
    End Sub


    <TestMethod>
    Public Sub BackgroundWorkerPool_DisposedWithWaitingItems_NotCountedAfterEnd()
        Dim before = BackgroundWork.PendingCount

        Using release As New ManualResetEventSlim(False), started As New ManualResetEventSlim(False)
            Dim pool As New BackgroundWorkerPool(Of Integer)(
                1,
                Sub(item, token)
                    started.Set()
                    release.Wait(5000)
                End Sub)

            For n = 1 To 3
                Dim id = n
                pool.QueueWorkItem(id, Function(i) i = id)
            Next

            Assert.IsTrue(started.Wait(5000))

            pool.Dispose()
            release.Set()

            Assert.IsTrue(SpinWait.SpinUntil(Function() BackgroundWork.PendingCount <= before, 5000))
        End Using
    End Sub

#End Region

End Class
