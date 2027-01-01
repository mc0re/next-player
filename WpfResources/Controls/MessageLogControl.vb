Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports Common


<TemplatePart(Name:="PART_Scroller", Type:=GetType(TextBox))>
Public Class MessageLogControl
    Inherits Control
    Implements IMessageLog

#Region " MessageShown event "

    ''' <summary>
    ''' A line from an <see cref="IMessageLog"/> member was added to the list.
    ''' </summary>
    ''' <remarks>UI thread; once per line shown (a line equal to the one before it is not shown again).</remarks>
    Public Event MessageShown As EventHandler(Of MessageShownEventArgs)

#End Region


#Region " Fields "

    ''' <summary>
    ''' Last output line, to avoid obvious duplicates.
    ''' </summary>
    Private mLastLine As String


    Private mScroller As TextBox

#End Region


#Region " OfflineText property "

    Public Property OfflineText As String

#End Region


#Region " VoiceConfig property "

    Private mVoiceConfig As IVoiceConfiguration


    Public ReadOnly Property VoiceConfig As IVoiceConfiguration
        Get
            If mVoiceConfig Is Nothing Then
                mVoiceConfig = InterfaceMapper.GetImplementation(Of IVoiceConfiguration)()
            End If

            Return mVoiceConfig
        End Get
    End Property

#End Region


#Region " Speaker property "

    Private mSpeaker As ISpeechSynthesizer


    Public ReadOnly Property Speaker As ISpeechSynthesizer
        Get
            If mSpeaker Is Nothing Then
                mSpeaker = InterfaceMapper.GetImplementation(Of ISpeechSynthesizer)()
            End If

            Return mSpeaker
        End Get
    End Property

#End Region


#Region " FileCacheSize read-only dependency property "

    Private Shared ReadOnly FileCacheSizePropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(FileCacheSize), GetType(Integer), GetType(MessageLogControl), New PropertyMetadata(0))


    Public Shared ReadOnly FileCacheSizeProperty As DependencyProperty = FileCacheSizePropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Current file cache size, in bytes")>
    Public Property FileCacheSize As Integer
        Get
            Return CInt(GetValue(FileCacheSizeProperty))
        End Get
        Private Set(value As Integer)
            SetValue(FileCacheSizePropertyKey, value)
        End Set
    End Property

#End Region


#Region " SampleCacheSize read-only dependency property "

    Private Shared ReadOnly SampleCacheSizePropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(SampleCacheSize), GetType(Integer), GetType(MessageLogControl), New PropertyMetadata(0))


    Public Shared ReadOnly SampleCacheSizeProperty As DependencyProperty = SampleCacheSizePropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Current sample cache size, in bytes")>
    Public Property SampleCacheSize As Integer
        Get
            Return CInt(GetValue(SampleCacheSizeProperty))
        End Get
        Private Set(value As Integer)
            SetValue(SampleCacheSizePropertyKey, value)
        End Set
    End Property

#End Region


#Region " FigureCacheSize read-only dependency property "

    Private Shared ReadOnly FigureCacheSizePropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(FigureCacheSize), GetType(Long), GetType(MessageLogControl), New PropertyMetadata(0L))


    Public Shared ReadOnly FigureCacheSizeProperty As DependencyProperty = FigureCacheSizePropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Current Geometry figure cache size, in bytes")>
    Public Property FigureCacheSize As Long
        Get
            Return CLng(GetValue(FigureCacheSizeProperty))
        End Get
        Private Set(value As Long)
            SetValue(FigureCacheSizePropertyKey, value)
        End Set
    End Property

#End Region


#Region " TriggerCount read-only dependency property "

    Private Shared ReadOnly TriggerCountPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(TriggerCount), GetType(Integer), GetType(MessageLogControl), New PropertyMetadata(0))


    Public Shared ReadOnly TriggerCountProperty As DependencyProperty = TriggerCountPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Amount of set triggers")>
    Public Property TriggerCount As Integer
        Get
            Return CInt(GetValue(TriggerCountProperty))
        End Get
        Private Set(value As Integer)
            SetValue(TriggerCountPropertyKey, value)
        End Set
    End Property

#End Region


#Region " NextTriggerList read-only dependency property "

    Private Shared ReadOnly NextTriggerListPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(NextTriggerList), GetType(ObservableCollection(Of TriggerSummary)), GetType(MessageLogControl),
        New PropertyMetadata(New ObservableCollection(Of TriggerSummary)()))


    Public Shared ReadOnly NextTriggerListProperty As DependencyProperty = NextTriggerListPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("A list of set triggers")>
    Public Property NextTriggerList As ObservableCollection(Of TriggerSummary)
        Get
            Return CType(GetValue(NextTriggerListProperty), ObservableCollection(Of TriggerSummary))
        End Get
        Private Set(value As ObservableCollection(Of TriggerSummary))
            SetValue(NextTriggerListPropertyKey, value)
        End Set
    End Property

#End Region


#Region " NextTriggerName read-only dependency property "

    Private Shared ReadOnly NextTriggerNamePropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(NextTriggerName), GetType(String), GetType(MessageLogControl), New PropertyMetadata(String.Empty))


    Public Shared ReadOnly NextTriggerNameProperty As DependencyProperty = NextTriggerNamePropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Name of the next triggered action")>
    Public Property NextTriggerName As String
        Get
            Return CStr(GetValue(NextTriggerNameProperty))
        End Get
        Private Set(value As String)
            SetValue(NextTriggerNamePropertyKey, value)
        End Set
    End Property

#End Region


#Region " IsDurationBusy read-only dependency property "

    Private Shared ReadOnly IsDurationBusyPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsDurationBusy), GetType(Boolean), GetType(MessageLogControl), New PropertyMetadata(False))


    Public Shared ReadOnly IsDurationBusyProperty As DependencyProperty = IsDurationBusyPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Whether duration calculation is ongoing")>
    Public Property IsDurationBusy As Boolean
        Get
            Return CBool(GetValue(IsDurationBusyProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsDurationBusyPropertyKey, value)
        End Set
    End Property

#End Region


#Region " IsWaveformBusy read-only dependency property "

    Private mWaveformWorkerCount As Integer


    Private Shared ReadOnly IsWaveformBusyPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsWaveformBusy), GetType(Boolean), GetType(MessageLogControl), New PropertyMetadata(False))


    Public Shared ReadOnly IsWaveformBusyProperty As DependencyProperty = IsWaveformBusyPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Whether waveform calculation is ongoing")>
    Public Property IsWaveformBusy As Boolean
        Get
            Return CBool(GetValue(IsWaveformBusyProperty))
        End Get
        Private Set(value As Boolean)
            If IsWaveformBusy = value Then Return
            SetValue(IsWaveformBusyPropertyKey, value)
        End Set
    End Property

#End Region


#Region " Text read-only dependency property "

    Private Shared ReadOnly TextPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(Text), GetType(String), GetType(MessageLogControl), New PropertyMetadata(""))


    Public Shared ReadOnly TextProperty As DependencyProperty = TextPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Log as full text")>
    Public Property Text As String
        Get
            Return CStr(GetValue(TextProperty))
        End Get
        Private Set(value As String)
            If Text = value Then Return
            SetValue(TextPropertyKey, value)
        End Set
    End Property

#End Region


#Region " ClearLog command "

    Public ReadOnly Property ClearLogCommand As New DelegateCommand(AddressOf ClearLogCommandExecuted)


    Private Sub ClearLogCommandExecuted(param As Object)
        Text = String.Empty
    End Sub

#End Region


#Region " Init and clean-up "

    Private Sub LoadedHandler() Handles Me.Loaded
        Text = OfflineText
        mScroller = CType(Template.FindName("PART_Scroller", Me), TextBox)
    End Sub

#End Region


#Region " IMessageLog implementation "

    Public Sub ClearLog(reason As String, shortReason As String) Implements IMessageLog.ClearLog
        AddTextMessage(MessageLevels.Information, "--- " & reason)
        AddVoiceMessage(MessageLevels.Information, shortReason)
    End Sub


    Public Sub LogKeyError(format As String, ParamArray args() As Object) Implements IMessageLog.LogKeyError
        AddText(MessageLevels.Error, format, args)
    End Sub


    Public Sub LogFileError(format As String, ParamArray args() As Object) Implements IMessageLog.LogFileError
        AddText(MessageLevels.Error, format, args)
    End Sub


    Public Sub LogAudioError(format As String, ParamArray args() As Object) Implements IMessageLog.LogAudioError
        AddText(MessageLevels.Error, format, args)
    End Sub


    Public Sub LogWarning(format As String, ParamArray args() As Object) Implements IMessageLog.LogWarning
        AddText(MessageLevels.Warning, format, args)
    End Sub


    Public Sub LogInformation(format As String, ParamArray args() As Object) Implements IMessageLog.LogInformation
        Dispatcher.BeginInvoke(Sub() AddTextMessage(MessageLevels.Information, String.Format(format, args)))
    End Sub


    Public Sub LogLicenseWarning(format As String, ParamArray args() As Object) Implements IMessageLog.LogLicenseWarning
        AddText(MessageLevels.Warning, format, args)
    End Sub


    Public Sub LogVoiceInfo(message As VoiceMessages, ParamArray args() As Object) Implements IMessageLog.LogVoiceInfo
        Dim level = MessageFeedback.GetLevel(message)

        Select Case message
            Case VoiceMessages.ErrorInStartListening
                AddTextMessage(level, String.Format("Error when preparing voice recognition: {0}.", args))
                AddVoiceMessage(level, "Error when preparing voice recognition")

            Case VoiceMessages.ErrorInGrammar
                AddTextMessage(level, String.Format("Error when building grammar: {0}.", args))
                AddVoiceMessage(level, "Error when building grammar")

            Case VoiceMessages.CommandNotFound
                AddTextMessage(level, String.Format("Command '{0}' not found.", args))
                AddVoiceMessage(level, String.Format("Command '{0}' not found.", args))

            Case VoiceMessages.RecognitionStarted
                AddTextMessage(level, "Voice recognition started.")
                AddVoiceMessage(level, "Voice recognition started.")

            Case VoiceMessages.RecognitionStopped
                AddTextMessage(level, "Voice recognition stopped.")
                AddVoiceMessage(level, "Voice recognition stopped.")

            Case VoiceMessages.RecognitionUpdated
                AddTextMessage(level, "Voice commands updated.")
                AddVoiceMessage(level, "Voice commands updated.")

            Case VoiceMessages.CommandRecognized
                AddTextMessage(level, String.Format("Voice command recognized '{0}', confidence {1:F2}.", args))
                AddVoiceMessage(level, CStr(args(0)))

            Case VoiceMessages.CommandRecognizedNoConfirmation
                AddTextMessage(level, String.Format("Voice command recognized '{0}', confidence {1:F2}.", args))

            Case VoiceMessages.CommandNotInList
                AddTextMessage(level, String.Format("Voice command '{0}' not found in the list.", args))
                AddVoiceMessage(level, String.Format("'{0}' not found.", args))

            Case VoiceMessages.CommandRejected
                AddTextMessage(level, String.Format("Voice command '{0}' rejected, confidence {1:F2}.", args))
                AddVoiceMessage(level, String.Format("'{0}' rejected.", args))

            Case VoiceMessages.YieldCommandList
                AddTextMessage(level, String.Format("Possible commands: {0}", args))
                AddVoiceMessage(level, String.Format("Possible commands: {0}", args), isRequested:=True)

            Case VoiceMessages.YieldTriggerList
                Dim triggers = String.Format("Current triggers: {0}", GenerateTriggersList())
                AddTextMessage(level, triggers)
                AddVoiceMessage(level, triggers, isRequested:=True)

            Case VoiceMessages.NoItemSelected
                AddTextMessage(level, "No item is selected in the playlist, command ignored.")
                AddVoiceMessage(level, "No item is selected in the playlist, command ignored.")

            Case Else
                AddTextMessage(MessageLevels.Error, String.Format("Unknown voice message '{0}'.", message))
        End Select
    End Sub


    ''' <summary>
    ''' As this method executes in another thread, send a thread-safe copy of the list.
    ''' </summary>
    Public Sub LogTriggerInfo(triggerList As IEnumerable(Of TriggerSummary)) Implements IMessageLog.LogTriggerInfo
        Dispatcher.BeginInvoke(
            Sub()
                Dim tlst = triggerList.ToList()
                TriggerCount = tlst.Count
                Dim lst = NextTriggerList
                lst.Clear()

                If TriggerCount > 0 Then
                    NextTriggerName = tlst.First().NextAction
                    For Each tr In tlst
                        lst.Add(tr)
                    Next
                End If
            End Sub)
    End Sub


    Public Sub LogDurationWork(ByVal working As Boolean) Implements IMessageLog.LogDurationWork
        Dispatcher.BeginInvoke(Sub() IsDurationBusy = working)
    End Sub


    Public Sub LogWaveformWork(ByVal working As Boolean) Implements IMessageLog.LogWaveformWork
        Dispatcher.BeginInvoke(
            Sub()
                mWaveformWorkerCount += If(working, 1, -1)
                IsWaveformBusy = (mWaveformWorkerCount > 0)
            End Sub)
    End Sub


    Public Sub LogTriggerMessage(format As String, ParamArray args() As Object) Implements IMessageLog.LogTriggerMessage
        AddText(MessageLevels.Warning, format, args)
    End Sub


    Public Sub LogPowerPointError(format As String, ParamArray args() As Object) Implements IMessageLog.LogPowerPointError
        AddText(MessageLevels.Error, format, args)
    End Sub


    Public Sub LogFileCacheInfo(size As Integer) Implements IMessageLog.LogFileCacheInfo
        Dispatcher.BeginInvoke(Sub() FileCacheSize = size)
    End Sub


    Public Sub LogSampleCacheInfo(size As Integer) Implements IMessageLog.LogSampleCacheInfo
        Dispatcher.BeginInvoke(Sub() SampleCacheSize = size)
    End Sub


    Public Sub LogFigureCacheInfo(size As Long) Implements IMessageLog.LogFigureCacheInfo
        Dispatcher.BeginInvoke(Sub() FigureCacheSize = size)
    End Sub


    Public Sub LogCommandExecuted(message As CommandMessages, ParamArray args() As Object) Implements IMessageLog.LogCommandExecuted
        Dim level = MessageFeedback.GetLevel(message)

        Select Case message
            Case CommandMessages.VolumeSet
                AddVoiceMessage(level, String.Format("Volume {0:F2}.", args))

            Case CommandMessages.PanningSet
                AddVoiceMessage(level, String.Format("Panning {0:F2}.", args))

            Case CommandMessages.CoordinateXSet
                AddVoiceMessage(level, String.Format("X {0:F2}.", args))

            Case CommandMessages.CoordinateYSet
                AddVoiceMessage(level, String.Format("Y {0:F2}.", args))

            Case CommandMessages.CoordinateZSet
                AddVoiceMessage(level, String.Format("Z {0:F2}.", args))

            Case CommandMessages.Started
                AddVoiceMessage(level, String.Format("Playing {0}.", args))

            Case CommandMessages.StartPassive
                AddVoiceMessage(level, "Waiting for command or time.")

            Case CommandMessages.Stopped
                AddVoiceMessage(level, String.Format("Stopped {0}.", args))

            Case CommandMessages.Paused
                AddVoiceMessage(level, "Playlist paused.")

            Case CommandMessages.Selected
                AddVoiceMessage(level, String.Format("Selected {0}, {1}.", args))

            Case CommandMessages.StartedFromMark
                AddTextMessage(level, String.Format("{0}: playing from the mark at {1:mm\:ss}.", args))
                AddVoiceMessage(level, String.Format("Playing {0} from the mark.", args))

            Case CommandMessages.EndedBeforeMark
                AddTextMessage(level, String.Format(
                    "{0}: by the mark at {1:mm\:ss} it has already ended; the show goes on from there.", args))
                AddVoiceMessage(level, String.Format("{0} has already ended at the mark.", args))

            Case CommandMessages.MarkSet
                AddVoiceMessage(level, String.Format("Mark at {0:mm\:ss}.", args))

            Case CommandMessages.MarkNotSetNoPosition
                AddTextMessage(level, "No playback position: mark not set.")
                AddVoiceMessage(level, "No playback position: mark not set.")

            Case CommandMessages.MarkNotSetNotLoaded
                AddTextMessage(level, "File not loaded: mark not set.")
                AddVoiceMessage(level, "File not loaded: mark not set.")

            Case CommandMessages.MarkRemoved
                AddVoiceMessage(level, "Mark removed.")

            Case CommandMessages.MarksRemoved
                AddVoiceMessage(level, String.Format("{0} mark(s) removed.", args))

            Case CommandMessages.AddPlaceBefore
                AddVoiceMessage(level, "New actions go before the selected action.")

            Case CommandMessages.AddPlaceAfter
                AddVoiceMessage(level, "New actions go after the selected action.")

            Case CommandMessages.AddPlaceEnd
                AddVoiceMessage(level, "New actions go at the end of the playlist.")

            Case CommandMessages.RelativeVolumeSet
                Dim line = FormatRelativeVolume(CDbl(args(0)), CDbl(args(1)))
                AddTextMessage(level, line)
                AddVoiceMessage(level, line)

            Case Else
                AddTextMessage(MessageLevels.Error, String.Format("Unknown command message '{0}'.", message))
        End Select
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Show the line of an unexpected error in the message list, without voice feedback.
    ''' </summary>
    ''' <remarks>
    ''' Any thread.
    ''' </remarks>
    Public Sub LogUnexpectedError(line As String)
        Dispatcher.BeginInvoke(
            Sub()
                If line = mLastLine Then Return

                mLastLine = line
                ShowTextMessage(line)
            End Sub)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Show the text in the list and speak it, on the UI thread.
    ''' </summary>
    Private Sub AddText(level As MessageLevels, format As String, ParamArray args() As Object)
        Dispatcher.BeginInvoke(
            Sub()
                Dim message = String.Format(format, args)
                AddTextMessage(level, message)
                AddVoiceMessage(level, message)
            End Sub)
    End Sub


    ''' <summary>
    ''' Show the line with the prefix of its level and report it (<see cref="MessageShown"/>).
    ''' </summary>
    Private Sub AddTextMessage(level As MessageLevels, message As String)
        If message = mLastLine Then Return

        mLastLine = message
        Dispatcher.BeginInvoke(
            Sub()
                ShowTextMessage(MessageFeedback.AddPrefix(level, message))
                RaiseEvent MessageShown(Me, New MessageShownEventArgs(level, message))
            End Sub)
    End Sub


    ''' <summary>
    ''' Add the line to the list, or keep it until the list is loaded.
    ''' </summary>
    ''' <remarks>
    ''' UI thread.
    ''' </remarks>
    Private Sub ShowTextMessage(message As String)
        If IsLoaded Then
            Text = Text & message & vbCrLf
            mScroller?.ScrollToEnd()
        Else
            OfflineText = OfflineText & message & vbCrLf
        End If
    End Sub


    ''' <summary>
    ''' Speak the text with the prefix of its level when the voice feedback speaks that level.
    ''' </summary>
    ''' <param name="isRequested">A list the operator asked for: spoken whatever the switches, also with voice control off.</param>
    Private Sub AddVoiceMessage(level As MessageLevels, str As String, Optional isRequested As Boolean = False)
        Dispatcher.BeginInvoke(
            Sub()
                Dim spoken = MessageFeedback.GetSpokenText(level, str, VoiceConfig, isRequested)

                If spoken IsNot Nothing Then
                    Speaker?.Speak(spoken)
                End If
            End Sub)
    End Sub


    Private Function GenerateTriggersList() As Object
        If NextTriggerList.Count = 0 Then Return "None"

        Dim lst = NextTriggerList.Select(Function(t) $"{t.NextAction} at {TimeToHuman(t.IsAbsolute, t.NextTime)}")
        Return String.Join(", ", lst)
    End Function


    Private Function TimeToHuman(isAbsolute As Boolean, time As Date) As String
        If isAbsolute Then
            Return "Exactly " + time.ToString("T")
        Else
            Dim hr = If(time.Hour > 0, $"{time.Hour} hour ", "")
            Dim ms = $"{time.Minute}:{time.Second}"
            Return hr + ms
        End If
    End Function


    ''' <summary>
    ''' The line of a relative volume step: what changed, by how many percent.
    ''' </summary>
    Private Shared Function FormatRelativeVolume(selectedFactor As Double, othersFactor As Double) As String
        Dim parts = {DescribeChange("this action", selectedFactor), DescribeChange("other actions", othersFactor)}.
            Where(Function(part) part IsNot Nothing).
            ToList()

        If parts.Count = 0 Then Return "No volume changed."

        Dim line = String.Join(", ", parts) & "."
        Return Char.ToUpper(line(0)) & line.Substring(1)
    End Function


    Private Shared Function DescribeChange(subject As String, factor As Double) As String
        If factor = 1 Then Return Nothing

        Dim verb = If(factor > 1, "raised", "lowered")
        Return $"{subject} {verb} by {Math.Abs(factor - 1):P1}"
    End Function

#End Region

End Class
