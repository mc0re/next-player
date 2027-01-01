Imports System.Globalization
Imports System.IO
Imports System.Speech.AudioFormat
Imports System.Speech.Synthesis
Imports System.Threading.Tasks
Imports Common


''' <summary>
''' Speaks the voice feedback: renders each phrase on a pool thread and hands it to the voice player.
''' </summary>
Public NotInheritable Class SpeechSynthesizerControl
    Implements ISpeechSynthesizer

#Region " Fields "

    ''' <remarks>Used on the UI thread and on the rendering thread: guarded by <see cref="mSynthLock"/>.</remarks>
    Private ReadOnly mSynth As New SpeechSynthesizer


    Private ReadOnly mSynthLock As New Object()


    ''' <summary>
    ''' The player of the phrases; created at the first phrase, disposed by <see cref="Setup"/>.
    ''' </summary>
    ''' <remarks>UI thread.</remarks>
    Private mPlayer As IVoicePlayer


    Private mVoiceConfig As IVoiceConfiguration


    ''' <summary>
    ''' The rendering of the phrase asked for last: each phrase is rendered after the one before it.
    ''' </summary>
    ''' <remarks>UI thread.</remarks>
    Private mLastPhrase As Task = Task.CompletedTask

#End Region


#Region " SynthesizedVoices property "

    Private mSynthesizedVoices As IEnumerable(Of String)


    Public ReadOnly Property SynthesizedVoices As IEnumerable(Of String) Implements ISpeechSynthesizer.SynthesizedVoices
        Get
            If mSynthesizedVoices Is Nothing Then
                SyncLock mSynthLock
                    mSynthesizedVoices = mSynth.GetInstalledVoices().
                        Where(Function(v) v.Enabled AndAlso v.VoiceInfo.Culture.TwoLetterISOLanguageName = "en").
                        Select(Function(v) v.VoiceInfo.Name).
                        ToList()
                End SyncLock
            End If

            Return mSynthesizedVoices
        End Get
    End Property

#End Region


#Region " API "

    ''' <inheritdoc/>
    ''' <remarks>UI thread. The player of the earlier settings is disposed; a phrase not yet handed to it is not heard.</remarks>
    Public Sub Setup() Implements ISpeechSynthesizer.Setup
        mVoiceConfig = InterfaceMapper.GetImplementation(Of IVoiceConfiguration)()
        TryCast(mPlayer, IDisposable)?.Dispose()
        mPlayer = Nothing

        SyncLock mSynthLock
            Try
                mSynth.SelectVoice(mVoiceConfig.VoiceControlFeedbackVoice)
            Catch
                ' Use default
            End Try
        End SyncLock
    End Sub


    ''' <inheritdoc/>
    ''' <remarks>
    ''' UI thread; returns at once. Whatever is asked is spoken, also with voice control off: the callers decide
    ''' (MessageFeedback). Nothing is rendered without a feedback channel (0). The phrases are rendered one after another
    ''' on a pool thread and handed to the player in the order asked for; each cuts the one still playing.
    ''' </remarks>
    Public Sub Speak(text As String) Implements ISpeechSynthesizer.Speak
        Dim channelNo = mVoiceConfig.VoiceControlFeedbackChannel
        If channelNo <= 0 Then Return

        If mPlayer Is Nothing Then
            mPlayer = InterfaceMapper.GetImplementation(Of IVoicePlayer)()
        End If

        ' The voice setting is read here, on the UI thread
        Dim prompt = SplitText(text)
        Dim player = mPlayer
        mLastPhrase = mLastPhrase.ContinueWith(Sub(t) Render(prompt, player, channelNo), TaskScheduler.Default)
    End Sub


    ''' <summary>
    ''' A task that completes when every phrase asked for so far has been rendered and handed to the player.
    ''' </summary>
    ''' <remarks>UI thread.</remarks>
    Public Function WhenSpoken() As Task
        Return mLastPhrase
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Render the phrase and hand it to the player.
    ''' </summary>
    ''' <remarks>
    ''' Runs on a pool thread, one phrase at a time. A failure is reported, not thrown, so the next phrase is still spoken.
    ''' </remarks>
    Private Sub Render(prompt As PromptBuilder, player As IVoicePlayer, channelNo As Integer)
        Try
            Dim audioStream As New MemoryStream()

            SyncLock mSynthLock
                ' The format must match the one NAudioPlayer reads the stream with
                mSynth.SetOutputToAudioStream(
                    audioStream, New SpeechAudioFormatInfo(44100, AudioBitsPerSample.Sixteen, AudioChannel.Mono))

                Try
                    mSynth.Speak(prompt)
                Finally
                    mSynth.SetOutputToNull()
                End Try
            End SyncLock

            audioStream.Seek(0, SeekOrigin.Begin)
            player.PlayAndForget(audioStream, channelNo)

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            Trace.TraceError("Voice feedback cannot be rendered: {0}", ex)
            InterfaceMapper.GetImplementation(Of IUnexpectedErrorReport)(True)?.Report(ex, NameOf(SpeechSynthesizerControl))
        End Try
    End Sub


    ''' <summary>
    ''' Assume Russian for non-English characters.
    ''' </summary>
    Private Function SplitText(text As String) As PromptBuilder
        Dim pb As New PromptBuilder()
        If String.IsNullOrEmpty(text) Then Return pb

        Dim startIdx = 0
        Dim startIsAscii = AscW(text(0)) <= 127
        Dim nextIdx = startIdx
        Dim nextIsAscii = startIsAscii

        While True
            If nextIdx >= text.Length Then
                ' Text ended, append the found block
                pb.AppendText(text.Substring(startIdx, text.Length - startIdx))
                pb.EndVoice()
                Exit While
            End If

            If startIsAscii <> nextIsAscii AndAlso nextIdx - startIdx > 0 Then
                ' Language has changed, append the found block
                pb.AppendText(text.Substring(startIdx, nextIdx - startIdx - 1))
                pb.EndVoice()
                startIdx = nextIdx - 1
            End If

            If startIsAscii <> nextIsAscii OrElse nextIdx = 0 Then
                ' Language is initialized or has changed, set the voice
                If nextIsAscii Then
                    pb.StartVoice(mVoiceConfig.VoiceControlFeedbackVoice)
                Else
                    pb.StartVoice(CultureInfo.GetCultureInfo("ru-RU"))
                End If

                startIsAscii = nextIsAscii
            End If

            Dim ch = text(nextIdx)
            nextIdx += 1

            If Not Char.IsLetter(ch) Then Continue While

            nextIsAscii = AscW(ch) <= 127
        End While

        Return pb
    End Function

#End Region

End Class
