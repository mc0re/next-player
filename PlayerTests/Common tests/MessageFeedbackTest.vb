Imports Common
Imports NextPlayer
Imports Serilog
Imports Serilog.Events
Imports Serilog.Sinks.InMemory


<TestClass>
<TestCategory("Message list")>
Public Class MessageFeedbackTest

#Region " Test utility "

    Private Shared Function CreateLogger(sink As InMemorySink) As ILogger
        Return New LoggerConfiguration().WriteTo.Sink(sink).CreateLogger()
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    <DataRow(VoiceMessages.ErrorInStartListening, MessageLevels.Error)>
    <DataRow(VoiceMessages.ErrorInGrammar, MessageLevels.Error)>
    <DataRow(VoiceMessages.CommandNotFound, MessageLevels.Warning)>
    <DataRow(VoiceMessages.NoItemSelected, MessageLevels.Information)>
    <DataRow(VoiceMessages.RecognitionStarted, MessageLevels.Information)>
    <DataRow(VoiceMessages.RecognitionStopped, MessageLevels.Information)>
    <DataRow(VoiceMessages.CommandRecognized, MessageLevels.Information)>
    <DataRow(VoiceMessages.CommandNotInList, MessageLevels.Information)>
    <DataRow(VoiceMessages.CommandRejected, MessageLevels.Information)>
    <DataRow(VoiceMessages.YieldCommandList, MessageLevels.Information)>
    Public Sub MessageFeedback_VoiceMessageLevel_Ok(message As VoiceMessages, expected As MessageLevels)
        Assert.AreEqual(expected, MessageFeedback.GetLevel(message))
    End Sub


    <TestMethod>
    <DataRow(CommandMessages.MarkNotSetNoPosition, MessageLevels.Information)>
    <DataRow(CommandMessages.MarkNotSetNotLoaded, MessageLevels.Information)>
    <DataRow(CommandMessages.Started, MessageLevels.Information)>
    <DataRow(CommandMessages.VolumeSet, MessageLevels.Information)>
    <DataRow(CommandMessages.EndedBeforeMark, MessageLevels.Information)>
    <DataRow(CommandMessages.RelativeVolumeSet, MessageLevels.Information)>
    Public Sub MessageFeedback_CommandMessageLevel_Ok(message As CommandMessages, expected As MessageLevels)
        Assert.AreEqual(expected, MessageFeedback.GetLevel(message))
    End Sub


    <TestMethod>
    <DataRow(MessageLevels.Information, "Playing Flute.", "Playing Flute.")>
    <DataRow(MessageLevels.Warning, "Physical channel 'A' is clipping.", "Warning: Physical channel 'A' is clipping.")>
    <DataRow(MessageLevels.Error, "File not found: a.wav", "Error: File not found: a.wav")>
    <DataRow(MessageLevels.Error, "Error playing 'a': broken", "Error playing 'a': broken")>
    <DataRow(MessageLevels.Error, "error when building grammar", "error when building grammar")>
    <DataRow(MessageLevels.Warning, "Warning: twice", "Warning: twice")>
    <DataRow(MessageLevels.Warning, "", "")>
    Public Sub MessageFeedback_AddPrefix_Ok(level As MessageLevels, text As String, expected As String)
        Assert.AreEqual(expected, MessageFeedback.AddPrefix(level, text))
    End Sub


    <TestMethod>
    <DataRow(MessageLevels.Error, True, False, True, False, "Error: Text.")>
    <DataRow(MessageLevels.Error, False, True, True, False, Nothing)>
    <DataRow(MessageLevels.Warning, True, False, True, False, Nothing)>
    <DataRow(MessageLevels.Warning, False, True, False, False, "Warning: Text.")>
    <DataRow(MessageLevels.Information, True, True, True, False, "Text.")>
    <DataRow(MessageLevels.Information, True, True, False, False, Nothing)>
    <DataRow(MessageLevels.Information, False, False, False, True, "Text.")>
    Public Sub MessageFeedback_SpokenText_BySwitches(level As MessageLevels, errors As Boolean, warnings As Boolean,
                                                     confirmations As Boolean, isRequested As Boolean, expected As String)
        Dim config As New TestVoiceConfiguration With {
            .IsVoiceControlEnabled = True,
            .VoiceFeedbackErrors = errors,
            .VoiceFeedbackWarnings = warnings,
            .VoiceFeedbackConfirmations = confirmations
        }

        Assert.AreEqual(expected, MessageFeedback.GetSpokenText(level, "Text.", config, isRequested))
    End Sub


    <TestMethod>
    <DataRow(MessageLevels.Error, False, Nothing)>
    <DataRow(MessageLevels.Warning, False, Nothing)>
    <DataRow(MessageLevels.Information, False, Nothing)>
    <DataRow(MessageLevels.Information, True, "Text.")>
    Public Sub MessageFeedback_VoiceControlOff_OnlyListsSpoken(level As MessageLevels, isRequested As Boolean, expected As String)
        Dim config As New TestVoiceConfiguration With {
            .IsVoiceControlEnabled = False,
            .VoiceFeedbackErrors = True,
            .VoiceFeedbackWarnings = True,
            .VoiceFeedbackConfirmations = True
        }

        Assert.AreEqual(expected, MessageFeedback.GetSpokenText(level, "Text.", config, isRequested))
    End Sub


    <TestMethod>
    Public Sub MessageFeedback_NoSettings_Spoken()
        Assert.AreEqual("Warning: Text.", MessageFeedback.GetSpokenText(MessageLevels.Warning, "Text.", Nothing, False))
    End Sub


    <TestMethod>
    Public Sub MessageFeedback_EmptyText_Silent()
        Assert.IsNull(MessageFeedback.GetSpokenText(MessageLevels.Error, String.Empty, New TestVoiceConfiguration(), False))
    End Sub


    <TestMethod>
    Public Sub MessageListLog_Error_ErrorLevel()
        Dim sink As New InMemorySink()

        MessageListLog.Write(CreateLogger(sink), MessageLevels.Error, "File not found: a.wav")

        Assert.AreEqual(1, sink.LogEvents.Count())
        Assert.AreEqual(LogEventLevel.Error, sink.LogEvents.Single().Level)
        Assert.AreEqual("Message list: File not found: a.wav", sink.LogEvents.Single().RenderMessage())
    End Sub


    <TestMethod>
    Public Sub MessageListLog_Warning_WarningLevel()
        Dim sink As New InMemorySink()

        MessageListLog.Write(CreateLogger(sink), MessageLevels.Warning, "Physical channel 'A' is clipping.")

        Assert.AreEqual(1, sink.LogEvents.Count())
        Assert.AreEqual(LogEventLevel.Warning, sink.LogEvents.Single().Level)
        Assert.AreEqual("Message list: Physical channel 'A' is clipping.", sink.LogEvents.Single().RenderMessage())
    End Sub


    <TestMethod>
    Public Sub MessageListLog_Information_NotWritten()
        Dim sink As New InMemorySink()

        MessageListLog.Write(CreateLogger(sink), MessageLevels.Information, "Playing Flute.")

        Assert.AreEqual(0, sink.LogEvents.Count())
    End Sub


    <TestMethod>
    Public Sub MessageListLog_NoLogger_Ok()
        MessageListLog.Write(Nothing, MessageLevels.Error, "x")
    End Sub

#End Region

End Class
