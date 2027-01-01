Imports AudioChannelLibrary
Imports Common


<TestClass>
<TestCategory("Audio configuration")>
Public Class VoiceFeedbackRouteTest

    Private mStorage As TestAudioEnvironmentStorage


    <TestInitialize>
    Public Sub Setup()
        SetupTestIo()

        ' Three outputs on logical channel 1, the link to the third is disabled
        mStorage = New TestAudioEnvironmentStorage("1;1;1:0:+:disabled")
        mStorage.Logical.Channel(1).Description = "Main"

        mStorage.Physical.Channel(1).AudioInterface = New WaveOutAudioInterface()
        mStorage.Physical.Channel(1).Description = "Left"
        mStorage.Physical.Channel(2).AudioInterface = New WaveOutAudioInterface()
        mStorage.Physical.Channel(2).Description = "Right"
        mStorage.Physical.Channel(3).Description = "Sub"
    End Sub


    <TestMethod>
    Public Sub VoiceFeedbackRoute_NoChannel_NotSpoken()
        Assert.AreEqual(VoiceFeedbackRoutes.NoChannel, VoiceFeedbackRoute.Check(mStorage.Logical, mStorage, 0))
        Assert.AreEqual(
            "Voice feedback is not spoken: no feedback channel is chosen (Settings, Voice control).",
            VoiceFeedbackRoute.GetNotice(mStorage.Logical, mStorage, 0, "Stage"))
    End Sub


    <TestMethod>
    Public Sub VoiceFeedbackRoute_ChannelNotInPlaylist_NotSpoken()
        Assert.AreEqual(VoiceFeedbackRoutes.ChannelMissing, VoiceFeedbackRoute.Check(mStorage.Logical, mStorage, 7))
        Assert.AreEqual(
            "Voice feedback channel 7 is not in this playlist: the feedback is not spoken.",
            VoiceFeedbackRoute.GetNotice(mStorage.Logical, mStorage, 7, "Stage"))
    End Sub


    <TestMethod>
    Public Sub VoiceFeedbackRoute_NoEnabledOutput_NotSpoken()
        mStorage.Physical.Channel(1).IsEnabled = False
        mStorage.Physical.Channel(2).IsEnabled = False

        Assert.AreEqual(VoiceFeedbackRoutes.NoOutputs, VoiceFeedbackRoute.Check(mStorage.Logical, mStorage, 1))
        Assert.AreEqual(
            "Voice feedback channel 1 'Main' has no physical channel in environment 'Stage': the feedback is not spoken.",
            VoiceFeedbackRoute.GetNotice(mStorage.Logical, mStorage, 1, "Stage"))
    End Sub


    <TestMethod>
    Public Sub VoiceFeedbackRoute_EnabledOutputs_Plays()
        Assert.AreEqual(VoiceFeedbackRoutes.Plays, VoiceFeedbackRoute.Check(mStorage.Logical, mStorage, 1))
        Assert.IsNull(VoiceFeedbackRoute.GetNotice(mStorage.Logical, mStorage, 1, "Stage"))
    End Sub

End Class
