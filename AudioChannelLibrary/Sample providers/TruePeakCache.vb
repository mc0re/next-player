Imports System.Collections.Concurrent
Imports System.Threading
Imports Common
Imports NAudio.Wave


''' <summary>
''' The true peaks of the playlist's files (<see cref="TruePeakMeter"/>), measured in the background before they play
''' (or taken from the playlist, <see cref="Store"/>) and kept for the process: an input needs its file's peak before
''' the first sample (<see cref="DeviceInput.VolumeCeiling"/>).
''' </summary>
''' <remarks>
''' One file at a time on a thread of its own below normal priority; the files are read by the registered
''' <see cref="IInputStreamProvider"/> (<see cref="IInputStreamProvider.CreateFileStream"/>: not into the playback cache).
''' Kept per path and last write time: a file with another time is forgotten and measured again.
''' </remarks>
Public NotInheritable Class TruePeakCache

#Region " Fields "

    ''' <summary>
    ''' The measured peaks by path, with the last write time of the file measured.
    ''' </summary>
    Private ReadOnly mPeaks As New ConcurrentDictionary(Of String, (Timestamp As Date, Peak As Single))(
        StringComparer.OrdinalIgnoreCase)


    ''' <summary>
    ''' The thread that measures, started with the first request.
    ''' </summary>
    Private ReadOnly mWorker As Lazy(Of BackgroundWorkerPool(Of (FileName As String, Timestamp As Date)))


    ''' <summary>
    ''' Who waits for the end of a file's measurement, by path and last write time (<see cref="GetWaitKey"/>); under its
    ''' own lock.
    ''' </summary>
    Private ReadOnly mWaiting As New Dictionary(Of String, List(Of Action))(StringComparer.OrdinalIgnoreCase)

#End Region


#Region " Properties "

    ''' <summary>
    ''' The cache of the application; tests may replace it.
    ''' </summary>
    Public Shared Property [Default] As New TruePeakCache()

#End Region


#Region " Init and clean-up "

    Public Sub New()
        mWorker = New Lazy(Of BackgroundWorkerPool(Of (FileName As String, Timestamp As Date)))(
            Function() New BackgroundWorkerPool(Of (FileName As String, Timestamp As Date))(1, AddressOf MeasureQueued))
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Measure the file in the background, unless its peak for this last write time is known or being measured.
    ''' </summary>
    ''' <param name="timestamp">The file's last write time</param>
    ''' <param name="ended">
    ''' Called when the measurement this request waits for has ended, also when the file could not be read; not called
    ''' when the peak is known already (read it with <see cref="TryGetPeak"/> after the request)
    ''' </param>
    ''' <remarks>Any thread; returns at once. <paramref name="ended"/> runs on the measuring thread.</remarks>
    Public Sub Request(fileName As String, timestamp As Date, Optional ended As Action = Nothing)
        If String.IsNullOrEmpty(fileName) Then Return

        Dim known As (Timestamp As Date, Peak As Single)

        ' With the end of a measurement under one lock: a peak stored after the check calls this request's callback
        SyncLock mWaiting
            If mPeaks.TryGetValue(fileName, known) Then
                If known.Timestamp = timestamp Then Return

                ' Another content: its peak no longer holds
                mPeaks.TryRemove(fileName, known)
            End If

            If ended IsNot Nothing Then
                Dim key = GetWaitKey(fileName, timestamp)
                Dim waiting As List(Of Action) = Nothing

                If Not mWaiting.TryGetValue(key, waiting) Then
                    waiting = New List(Of Action)()
                    mWaiting.Add(key, waiting)
                End If

                waiting.Add(ended)
            End If
        End SyncLock

        mWorker.Value.QueueWorkItem(
            (fileName, timestamp),
            Function(r) String.Equals(r.FileName, fileName, StringComparison.OrdinalIgnoreCase) AndAlso r.Timestamp = timestamp)
    End Sub


    ''' <summary>
    ''' The true peak of the file, when it was measured.
    ''' </summary>
    ''' <returns>False while the file is not measured (requested, being measured, or unreadable)</returns>
    ''' <remarks>Any thread; no disk access.</remarks>
    Public Function TryGetPeak(fileName As String, ByRef peak As Single) As Boolean
        peak = 0
        If String.IsNullOrEmpty(fileName) Then Return False

        Dim known As (Timestamp As Date, Peak As Single)
        If Not mPeaks.TryGetValue(fileName, known) Then Return False

        peak = known.Peak
        Return True
    End Function


    ''' <summary>
    ''' Keep a peak measured before, for the file with this last write time (one saved with the playlist).
    ''' </summary>
    ''' <remarks>Any thread; a measurement already requested still runs.</remarks>
    Public Sub Store(fileName As String, timestamp As Date, peak As Single)
        If String.IsNullOrEmpty(fileName) Then Return

        mPeaks(fileName) = (timestamp, peak)
    End Sub


    ''' <summary>
    ''' Measure the file now, on this thread, and keep its peak.
    ''' </summary>
    ''' <returns>Whether the file could be read</returns>
    Public Function Measure(fileName As String, timestamp As Date, Optional token As CancellationToken = Nothing) As Boolean
        Dim provider = InterfaceMapper.GetImplementation(Of IInputStreamProvider)(True)
        If provider Is Nothing Then Return False

        Dim peak As Single

        Try
            Using reader = provider.CreateFileStream(fileName)
                If reader Is Nothing Then Return False

                peak = TruePeakMeter.Measure(reader.ToSampleProvider(), token)
            End Using

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex) AndAlso Not TypeOf ex Is OperationCanceledException
            ' A file that cannot be read plays without a ceiling; its start reports the problem
            Return False
        End Try

        mPeaks(fileName) = (timestamp, peak)
        Return True
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Measure one requested file, then call those who wait for it.
    ''' </summary>
    ''' <remarks>The worker's thread: below normal, the show's threads come first.</remarks>
    Private Sub MeasureQueued(request As (FileName As String, Timestamp As Date), token As CancellationToken)
        Thread.CurrentThread.Priority = ThreadPriority.BelowNormal
        Dim key = GetWaitKey(request.FileName, request.Timestamp)
        Dim waiting As List(Of Action) = Nothing

        Try
            Measure(request.FileName, request.Timestamp, token)
        Finally
            SyncLock mWaiting
                If mWaiting.TryGetValue(key, waiting) Then
                    mWaiting.Remove(key)
                End If
            End SyncLock
        End Try

        If waiting Is Nothing Then Return

        For Each ended In waiting
            ended()
        Next
    End Sub


    ''' <summary>
    ''' The key of <see cref="mWaiting"/>: one measurement of one content of the file.
    ''' </summary>
    Private Shared Function GetWaitKey(fileName As String, timestamp As Date) As String
        Return $"{timestamp.Ticks}|{fileName}"
    End Function

#End Region

End Class
