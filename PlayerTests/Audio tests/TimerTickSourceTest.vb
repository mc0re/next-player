Imports System.Threading
Imports PlayerActions


''' <summary>
''' The production tick source on its real timer; every wait is bounded.
''' </summary>
<TestClass>
<TestCategory("Audio manager")>
Public Class TimerTickSourceTest

#Region " Tests "

    <TestMethod>
    Public Sub TimerTickSource_Start_Ticks()
        Dim ticked As New ManualResetEventSlim(False)
        Using source As New TimerTickSource(10)
            AddHandler source.Tick, Sub() ticked.Set()

            source.Start()

            Assert.IsTrue(ticked.Wait(TimeSpan.FromSeconds(5)))
            Assert.AreEqual(10.0, source.Interval)
        End Using
    End Sub


    <TestMethod>
    Public Sub TimerTickSource_Stop_NoMoreTicks()
        Dim count = 0
        Dim first As New ManualResetEventSlim(False)
        Using source As New TimerTickSource(10)
            AddHandler source.Tick, Sub()
                                        Interlocked.Increment(count)
                                        first.Set()
                                    End Sub

            source.Start()

            Assert.IsTrue(first.Wait(TimeSpan.FromSeconds(5)))

            source.Stop()
            Thread.Sleep(50)

            Dim after = Volatile.Read(count)

            Thread.Sleep(200)

            Assert.AreEqual(after, Volatile.Read(count))
        End Using
    End Sub


    <TestMethod>
    Public Sub TimerTickSource_StartAfterDispose_Ignored()
        Dim source As New TimerTickSource(10)
        Dim ticked As New ManualResetEventSlim(False)
        AddHandler source.Tick, Sub() ticked.Set()

        source.Dispose()
        source.Start()
        source.Stop()

        Assert.IsFalse(ticked.Wait(TimeSpan.FromMilliseconds(200)))
    End Sub

#End Region

End Class
