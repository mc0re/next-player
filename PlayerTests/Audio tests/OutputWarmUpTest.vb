Imports Common
Imports NextPlayer
Imports Serilog
Imports Serilog.Events
Imports Serilog.Sinks.InMemory


<TestClass>
<TestCategory("NAudio player")>
Public Class OutputWarmUpTest

#Region " Fields "

    Private mSink As InMemorySink


    Private mLogger As ILogger

#End Region


#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <TestInitialize>
    Public Sub InitTest()
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        mSink = New InMemorySink()
        mLogger = New LoggerConfiguration().WriteTo.Sink(mSink).CreateLogger()
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' An environment with one physical channel per given output.
    ''' </summary>
    Private Shared Function CreateStorage(ParamArray outputs As TestFailingOutputInterface()) As TestAudioEnvironmentStorage
        Dim storage As New TestAudioEnvironmentStorage(String.Join(";", Enumerable.Repeat("1", outputs.Length)))

        For idx = 0 To outputs.Length - 1
            storage.Physical(idx).AudioInterface = outputs(idx)
            storage.Physical(idx).Description = $"Output {idx + 1}"
        Next

        Return storage
    End Function


    Private Function Warnings() As List(Of LogEvent)
        Return mSink.LogEvents.Where(Function(e) e.Level = LogEventLevel.Warning).ToList()
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub WarmUp_TwoOutputs_EachOpenedAndClosed()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first, second)

        Dim opened = OutputWarmUp.WarmUp(storage, mLogger)

        Assert.AreEqual(2, opened)

        For Each output In {first, second}
            Dim player = output.Players.Single()
            Assert.AreEqual(1, player.InitCount)
            Assert.IsTrue(player.IsDisposed)
            Assert.IsFalse(player.IsPlaying)
        Next
    End Sub


    <TestMethod>
    Public Sub WarmUp_DisabledOutput_Skipped()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first, second)
        storage.Physical(1).IsEnabled = False

        Dim opened = OutputWarmUp.WarmUp(storage, mLogger)

        Assert.AreEqual(1, opened)
        Assert.AreEqual(1, first.Players.Count)
        Assert.AreEqual(0, second.Players.Count)
    End Sub


    <TestMethod>
    Public Sub WarmUp_UnavailableDevice_LoggedAndSkipped()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface With {.IsUnavailable = True}
        Dim storage = CreateStorage(first, second)

        Dim opened = OutputWarmUp.WarmUp(storage, mLogger)

        Assert.AreEqual(1, opened)
        Assert.AreEqual(1, Warnings().Count)
        StringAssert.Contains(Warnings().Single().RenderMessage(), "Output 2")
    End Sub


    <TestMethod>
    Public Sub WarmUp_OpenThrows_LoggedAndSkipped()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface With {.ThrowOnInit = True}
        Dim storage = CreateStorage(first, second)

        Dim opened = OutputWarmUp.WarmUp(storage, mLogger)

        Assert.AreEqual(1, opened)
        Assert.AreEqual(1, Warnings().Count)
        StringAssert.Contains(Warnings().Single().RenderMessage(), "Output 2")
    End Sub


    <TestMethod>
    Public Sub WarmUp_SecondRun_OnlyNewDeviceOpened()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim warmDevices As New HashSet(Of Object)()
        OutputWarmUp.WarmUp(CreateStorage(first), mLogger, warmDevices)

        Dim opened = OutputWarmUp.WarmUp(CreateStorage(first, second), mLogger, warmDevices)

        Assert.AreEqual(1, opened)
        Assert.AreEqual(1, first.Players.Count)
        Assert.AreEqual(1, second.Players.Count)
    End Sub


    <TestMethod>
    Public Sub WarmUp_DeviceInUse_Skipped()
        Dim output As New TestFailingOutputInterface()
        output.SetDeviceInUse(True)
        Dim storage = CreateStorage(output)

        Dim opened = OutputWarmUp.WarmUp(storage, mLogger)

        Assert.AreEqual(0, opened)
        Assert.AreEqual(0, output.Players.Count)
    End Sub

#End Region

End Class
