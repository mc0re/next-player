Imports System.IO
Imports System.Reflection
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer


<TestClass>
<TestCategory("NAudio player")>
Public Class NAudioPlayerOutputTest

#Region " Helper class PlayerEvents "

    ''' <summary>
    ''' Records the events of one player.
    ''' </summary>
    Private NotInheritable Class PlayerEvents

        Public ReadOnly Property Opened As New AutoResetEvent(False)


        Public ReadOnly Property Failed As New AutoResetEvent(False)


        Public ReadOnly Property Ended As New AutoResetEvent(False)


        Public Property Reason As String


        Public Property EndError As String


        Public Sub New(pl As NAudioPlayer)
            AddHandler pl.MediaOpened, Sub(s, a) Opened.Set()
            AddHandler pl.MediaFailed,
                Sub(s, a)
                    Reason = a.Reason
                    Failed.Set()
                End Sub
            AddHandler pl.MediaEnded,
                Sub(s, a)
                    EndError = a.ErrorMessage
                    Ended.Set()
                End Sub
        End Sub


        ''' <summary>
        ''' Wait for the open to finish; True when the file opened.
        ''' </summary>
        Public Function WaitOpen() As Boolean
            Dim res = WaitHandle.WaitAny({Opened, Failed}, 5000)
            Assert.AreNotEqual(WaitHandle.WaitTimeout, res, "Neither opened nor failed.")

            Return res = 0
        End Function

    End Class

#End Region


#Region " Fields "

    Private mLog As TestMessageLog

#End Region


#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <ClassCleanup>
    Public Shared Sub CleanupClass()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub


    <TestInitialize>
    Public Sub InitTest()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' An environment with one link per given output, and a mono file of 1000 samples.
    ''' </summary>
    Private Shared Function CreateStorage(ParamArray outputs As AudioOutputInterfaceBase()) As TestAudioEnvironmentStorage
        Dim storage As New TestAudioEnvironmentStorage(String.Join(";", Enumerable.Repeat("1", outputs.Length)))

        For idx = 0 To outputs.Length - 1
            storage.Physical(idx).AudioInterface = outputs(idx)
        Next

        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(storage)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 1000"))

        Return storage
    End Function


    ''' <summary>
    ''' The number of handlers of the PropertyChanged event of the given object.
    ''' </summary>
    Private Shared Function CountHandlers(obj As PropertyChangedHelper) As Integer
        Dim field = GetType(PropertyChangedHelper).GetField(
            "PropertyChangedEvent", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim handlers = CType(field.GetValue(obj), [Delegate])

        Return If(handlers Is Nothing, 0, handlers.GetInvocationList().Length)
    End Function


    ''' <summary>
    ''' Mono 16 bit samples at 44.1 kHz, as the speech synthesizer produces them.
    ''' </summary>
    Private Shared Function CreateVoiceStream() As Stream
        Return New MemoryStream(New Byte(1999) {})
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub NAudioPlayer_PlayThrows_EndsWithError()
        Dim output As New TestFailingOutputInterface With {.ThrowOnPlay = True}
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()

        Assert.IsTrue(events.Ended.WaitOne(5000), "The file did not end.")
        StringAssert.Contains(events.EndError, "Device error in Play")

        Dim ran = False
        pl.Execute(Sub() ran = True)
        Assert.IsTrue(ran, "The player thread does not run any more.")

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_ExecuteThrows_CountedAsUnexpected()
        Dim errors As New TestUnexpectedErrorReport()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(errors)
        CreateStorage(New TestFailingOutputInterface())
        Dim pl As New NAudioPlayer()

        pl.Execute(Sub() Throw New InvalidOperationException("Test failure."))

        Assert.AreEqual(NameOf(NAudioPlayer), errors.Reports.Single().Source)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_PlayThrowsOnOneOutput_OtherPlays()
        Dim failing As New TestFailingOutputInterface With {.ThrowOnPlay = True}
        Dim working As New TestFailingOutputInterface()
        CreateStorage(failing, working)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()

        Assert.IsTrue(SpinWait.SpinUntil(Function() working.Players.Single().IsPlaying, 5000), "The other output does not play.")
        Assert.IsTrue(SpinWait.SpinUntil(Function() mLog.AudioErrors.Count > 0, 5000), "No message.")
        StringAssert.Contains(mLog.AudioErrors.Single(), "Device error in Play")
        Assert.IsTrue(failing.Players.Single().IsDisposed)
        Assert.IsFalse(events.Ended.WaitOne(200), "The file ended while an output plays.")

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_StopThrowsOnOneOutput_AllReleased()
        Dim failing As New TestFailingOutputInterface With {.ThrowOnStop = True}
        Dim working As New TestFailingOutputInterface()
        CreateStorage(failing, working)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()
        Assert.IsTrue(SpinWait.SpinUntil(Function() working.Players.Single().IsPlaying, 5000))

        Dim caller As New Thread(Sub() pl.Dispose()) With {.IsBackground = True}
        caller.Start()

        Assert.IsTrue(caller.Join(5000), "Dispose did not return.")
        Assert.IsTrue(working.Players.Single().IsStopped, "The other output still plays.")
        Assert.IsTrue(working.Players.Single().IsDisposed)
        Assert.IsTrue(failing.Players.Single().IsDisposed)
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_NoOutput_Fails()
        CreateStorage(
            New TestFailingOutputInterface With {.IsUnavailable = True},
            New TestFailingOutputInterface With {.IsUnavailable = True})
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)

        Assert.IsFalse(events.WaitOpen(), "Opened without an output.")
        StringAssert.Contains(events.Reason, "Logical channel 1 has no physical channel")
        Assert.AreEqual(2, mLog.AudioErrors.Count)
        StringAssert.Contains(mLog.AudioErrors(0), "is not available")

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_OpenAgain_NewPlayers()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        For openIdx = 1 To 3
            pl.Open("Any name.wav", 1)
            Assert.IsTrue(events.WaitOpen(), $"Open #{openIdx}: {events.Reason}")
            pl.Close()
        Next

        pl.Dispose()

        Assert.AreEqual(3, output.Players.Count)
        Assert.IsTrue(output.Players.All(Function(p) p.InitCount = 1 AndAlso p.IsDisposed))
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_OpenForDuration_NoOutputOpened()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 0)

        Assert.IsTrue(events.WaitOpen(), events.Reason)
        Assert.IsTrue(pl.NaturalDuration.HasTimeSpan)
        ' 1000 samples of 32 bit at 44.1 kHz; TimeSpan.FromSeconds rounds to milliseconds
        Assert.AreEqual(1000 / 44100.0, pl.NaturalDuration.TimeSpan.TotalSeconds, 0.001)
        Assert.AreEqual(0, output.Players.Count)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_VoiceTwice_NewPlayers()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.PlayAndForget(CreateVoiceStream(), 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.PlayAndForget(CreateVoiceStream(), 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)

        Assert.AreEqual(2, output.Players.Count)
        Assert.IsTrue(output.Players.All(Function(p) p.InitCount = 1))
        Assert.IsTrue(output.Players(0).IsDisposed, "The first phrase was not stopped.")
        Assert.IsTrue(output.Players(1).IsPlaying)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_OpenPlayDispose_NoHandlersLeft()
        Dim storage As New TestAudioEnvironmentStorage("1;1")
        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(storage)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(2, "0.5,0.25 x 1000"))

        Dim linkBefore = CountHandlers(storage.Links(0))
        Dim physicalBefore = CountHandlers(storage.Physical(0))
        Dim storageBefore = CountHandlers(storage)

        For playIdx = 1 To 5
            Dim pl As New NAudioPlayer()
            Dim events As New PlayerEvents(pl)

            pl.Open("Any name.wav", storage.Logical(0).Channel)
            Assert.IsTrue(events.WaitOpen(), events.Reason)
            pl.Play()
            Assert.IsTrue(events.Ended.WaitOne(10000), "The file did not end.")
            pl.Dispose()
        Next

        Assert.AreEqual(linkBefore, CountHandlers(storage.Links(0)), "Handlers on the link")
        Assert.AreEqual(physicalBefore, CountHandlers(storage.Physical(0)), "Handlers on the output")
        Assert.AreEqual(storageBefore, CountHandlers(storage), "Handlers on the environment")
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_PositionSetNotApplied_ReadBack()
        CreateStorage(New TestFailingOutputInterface())
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)
        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        Dim position As TimeSpan

        ' On the player thread the set cannot be applied before the read
        pl.Execute(Sub()
                       pl.Position = TimeSpan.FromMilliseconds(10)
                       position = pl.Position
                   End Sub)

        Assert.AreEqual(TimeSpan.FromMilliseconds(10), position)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_PositionSetBeforeOpened_PlaysThere()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()

        pl.Open("Any name.wav", 1)
        pl.Position = TimeSpan.FromMilliseconds(10)
        pl.Play()

        Assert.IsTrue(SpinWait.SpinUntil(Function() output.Players.Any(Function(p) p.IsPlaying), 5000), "Not playing.")
        Assert.AreEqual(10, pl.Position.TotalMilliseconds, 0.1)
        pl.Dispose()
    End Sub

#End Region

End Class
