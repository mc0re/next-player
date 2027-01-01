Imports Common


''' <summary>
''' Shows nothing; keeps the last list of pending triggers and counts the reports.
''' </summary>
''' <remarks>Called from the playback threads as well.</remarks>
Friend Class TestMessageLog
    Implements IMessageLog

    Private ReadOnly mLock As New Object()


    Private mTriggers As IList(Of TriggerSummary) = New List(Of TriggerSummary)()


    Private mTriggerReportCount As Integer


    Private mFileCacheSize As Integer


    Private mSampleCacheSize As Integer


    Private mFigureCacheSize As Long


    Private mWaveformWorkStarts As Integer


    ''' <summary>
    ''' The last size of the file cache reported.
    ''' </summary>
    Public ReadOnly Property FileCacheSize As Integer
        Get
            SyncLock mLock
                Return mFileCacheSize
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' The last size of the sample cache reported.
    ''' </summary>
    Public ReadOnly Property SampleCacheSize As Integer
        Get
            SyncLock mLock
                Return mSampleCacheSize
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' The last size of the figure cache reported.
    ''' </summary>
    Public ReadOnly Property FigureCacheSize As Long
        Get
            SyncLock mLock
                Return mFigureCacheSize
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' How often the waveform work was reported to start.
    ''' </summary>
    Public ReadOnly Property WaveformWorkStarts As Integer
        Get
            SyncLock mLock
                Return mWaveformWorkStarts
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' The pending triggers as last reported (what the operator sees).
    ''' </summary>
    Public ReadOnly Property Triggers As IList(Of TriggerSummary)
        Get
            SyncLock mLock
                Return mTriggers.ToList()
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' The pending triggers as last reported, in time order: "name@playlist ms", "name@hh:mm:ss" for the time of day.
    ''' </summary>
    Public ReadOnly Property PendingTriggers As String
        Get
            Return String.Join(" ", Triggers.Select(AddressOf FormatTrigger))
        End Get
    End Property


    ''' <summary>
    ''' How many times the pending triggers were reported.
    ''' </summary>
    Public ReadOnly Property TriggerReportCount As Integer
        Get
            SyncLock mLock
                Return mTriggerReportCount
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' The trigger messages shown to the operator.
    ''' </summary>
    Public ReadOnly Property TriggerMessages As New List(Of String)()


    ''' <summary>
    ''' The audio errors shown to the operator.
    ''' </summary>
    Public ReadOnly Property AudioErrors As New List(Of String)()


    ''' <summary>
    ''' The file errors shown to the operator.
    ''' </summary>
    Public ReadOnly Property FileErrors As New List(Of String)()


    ''' <summary>
    ''' The warnings shown to the operator.
    ''' </summary>
    Public ReadOnly Property Warnings As New List(Of String)()


    ''' <summary>
    ''' The information lines shown to the operator.
    ''' </summary>
    Public ReadOnly Property Informations As New List(Of String)()


    ''' <summary>
    ''' The command confirmations: the message and its arguments, "StartedFromMark B 00:00:05".
    ''' </summary>
    Public ReadOnly Property Commands As New List(Of String)()


    Public Sub ClearLog(reason As String, shortReason As String) Implements IMessageLog.ClearLog

    End Sub

    Public Sub LogKeyError(format As String, ParamArray args() As Object) Implements IMessageLog.LogKeyError

    End Sub

    Public Sub LogLicenseWarning(format As String, ParamArray args() As Object) Implements IMessageLog.LogLicenseWarning

    End Sub

    Public Sub LogFileError(format As String, ParamArray args() As Object) Implements IMessageLog.LogFileError
        SyncLock mLock
            FileErrors.Add(String.Format(format, args))
        End SyncLock
    End Sub

    Public Sub LogAudioError(format As String, ParamArray args() As Object) Implements IMessageLog.LogAudioError
        SyncLock mLock
            AudioErrors.Add(String.Format(format, args))
        End SyncLock
    End Sub

    Public Sub LogWarning(format As String, ParamArray args() As Object) Implements IMessageLog.LogWarning
        SyncLock mLock
            Warnings.Add(String.Format(format, args))
        End SyncLock
    End Sub

    Public Sub LogInformation(format As String, ParamArray args() As Object) Implements IMessageLog.LogInformation
        SyncLock mLock
            Informations.Add(String.Format(format, args))
        End SyncLock
    End Sub

    Public Sub LogPowerPointError(format As String, ParamArray args() As Object) Implements IMessageLog.LogPowerPointError

    End Sub

    Public Sub LogTriggerInfo(triggerList As IEnumerable(Of TriggerSummary)) Implements IMessageLog.LogTriggerInfo
        Dim copy = triggerList.ToList()

        SyncLock mLock
            mTriggers = copy
            mTriggerReportCount += 1
        End SyncLock
    End Sub

    Public Sub LogDurationWork(ByVal working As Boolean) Implements IMessageLog.LogDurationWork

    End Sub

    Public Sub LogWaveformWork(ByVal working As Boolean) Implements IMessageLog.LogWaveformWork
        If Not working Then Return

        SyncLock mLock
            mWaveformWorkStarts += 1
        End SyncLock
    End Sub

    Public Sub LogTriggerMessage(format As String, ParamArray args() As Object) Implements IMessageLog.LogTriggerMessage
        SyncLock mLock
            TriggerMessages.Add(String.Format(format, args))
        End SyncLock
    End Sub

    Public Sub LogVoiceInfo(message As VoiceMessages, ParamArray args() As Object) Implements IMessageLog.LogVoiceInfo

    End Sub

    Public Sub LogFileCacheInfo(size As Integer) Implements IMessageLog.LogFileCacheInfo
        SyncLock mLock
            mFileCacheSize = size
        End SyncLock
    End Sub

    Public Sub LogSampleCacheInfo(size As Integer) Implements IMessageLog.LogSampleCacheInfo
        SyncLock mLock
            mSampleCacheSize = size
        End SyncLock
    End Sub

    Public Sub LogFigureCacheInfo(size As Long) Implements IMessageLog.LogFigureCacheInfo
        SyncLock mLock
            mFigureCacheSize = size
        End SyncLock
    End Sub

    Public Sub LogCommandExecuted(message As CommandMessages, ParamArray args() As Object) Implements IMessageLog.LogCommandExecuted
        SyncLock mLock
            Commands.Add($"{message} {String.Join(" ", args)}".TrimEnd())
        End SyncLock
    End Sub


    Private Shared Function FormatTrigger(trigger As TriggerSummary) As String
        If trigger.IsAbsolute Then Return $"{trigger.NextAction}@{trigger.NextTime:HH\:mm\:ss}"

        Dim epoch = DateTimeOffset.FromUnixTimeMilliseconds(0).UtcDateTime
        Return $"{trigger.NextAction}@{CLng((trigger.NextTime - epoch).TotalMilliseconds)}"
    End Function

End Class
