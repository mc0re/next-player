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
''' Two or three files at a time (<see cref="GetWorkerCount"/>) on threads below normal priority, each file read whole
''' into memory; the files are read by the registered <see cref="IInputStreamProvider"/>
''' (<see cref="IInputStreamProvider.CreateFileStream"/>: not into the playback cache).
''' Kept per path and last write time: a file with another time is forgotten and measured again.
''' </remarks>
Public NotInheritable Class TruePeakCache

#Region " MeasurementsEnded event "

    ''' <summary>
    ''' Raised when the last measurement asked for has ended and the callbacks of its requests have run; a request made
    ''' afterwards starts a new pass.
    ''' </summary>
    ''' <remarks>Raised on a measuring thread.</remarks>
    Public Event MeasurementsEnded As EventHandler

#End Region


#Region " Fields "

    ''' <summary>
    ''' The measured peaks by path, with the last write time of the file measured.
    ''' </summary>
    Private ReadOnly mPeaks As New ConcurrentDictionary(Of String, (Timestamp As Date, Peak As Single))(
        StringComparer.OrdinalIgnoreCase)


    ''' <summary>
    ''' The threads that measure, started with the first request.
    ''' </summary>
    Private ReadOnly mWorker As Lazy(Of BackgroundWorkerPool(Of (FileName As String, Timestamp As Date)))


    ''' <summary>
    ''' Who waits for the end of a file's measurement, by path and last write time (<see cref="GetWaitKey"/>); also
    ''' the lock of <see cref="mQueued"/> and <see cref="mBusyCount"/>.
    ''' </summary>
    Private ReadOnly mWaiting As New Dictionary(Of String, List(Of Action))(StringComparer.OrdinalIgnoreCase)


    ''' <summary>
    ''' The measurements queued or under way, by <see cref="GetWaitKey"/>: a second request of one is not queued again.
    ''' </summary>
    Private ReadOnly mQueued As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)


    ''' <summary>
    ''' The measurements queued, under way or calling back their requests.
    ''' </summary>
    Private mBusyCount As Integer

#End Region


#Region " Properties "

    ''' <summary>
    ''' The cache of the application; tests may replace it.
    ''' </summary>
    Public Shared Property [Default] As New TruePeakCache()


    ''' <summary>
    ''' Whether a measurement is queued, under way or calling back.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public ReadOnly Property IsMeasuring As Boolean
        Get
            SyncLock mWaiting
                Return mBusyCount > 0
            End SyncLock
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' A cache that measures on <see cref="GetWorkerCount"/> threads.
    ''' </summary>
    Public Sub New()
        Me.New(GetWorkerCount(Environment.ProcessorCount))
    End Sub


    ''' <summary>
    ''' A cache that measures on the given number of threads.
    ''' </summary>
    Public Sub New(workerCount As Integer)
        mWorker = New Lazy(Of BackgroundWorkerPool(Of (FileName As String, Timestamp As Date)))(
            Function() New BackgroundWorkerPool(Of (FileName As String, Timestamp As Date))(workerCount, AddressOf MeasureQueued))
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
    ''' <remarks>Any thread; returns at once. <paramref name="ended"/> runs on a measuring thread.</remarks>
    Public Sub Request(fileName As String, timestamp As Date, Optional ended As Action = Nothing)
        If String.IsNullOrEmpty(fileName) Then Return

        Dim known As (Timestamp As Date, Peak As Single)
        Dim key = GetWaitKey(fileName, timestamp)

        ' With the end of a measurement under one lock: a peak stored after the check calls this request's callback
        SyncLock mWaiting
            If mPeaks.TryGetValue(fileName, known) Then
                If known.Timestamp = timestamp Then Return

                ' Another content: its peak no longer holds
                mPeaks.TryRemove(fileName, known)
            End If

            If ended IsNot Nothing Then
                Dim waiting As List(Of Action) = Nothing

                If Not mWaiting.TryGetValue(key, waiting) Then
                    waiting = New List(Of Action)()
                    mWaiting.Add(key, waiting)
                End If

                waiting.Add(ended)
            End If

            ' Queued or under way: this request's callback is called at its end
            If Not mQueued.Add(key) Then Return

            mBusyCount += 1
        End SyncLock

        ' The queue takes every request: duplicates are kept out above
        mWorker.Value.QueueWorkItem((fileName, timestamp), Function(r) False)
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


    ''' <summary>
    ''' The number of threads a cache measures on: a quarter of the processors, at least two and at most three (each
    ''' measurement holds a whole file in memory).
    ''' </summary>
    Friend Shared Function GetWorkerCount(processorCount As Integer) As Integer
        Return Math.Min(3, Math.Max(2, processorCount \ 4))
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Measure one requested file, then call those who wait for it; the last one of a pass raises
    ''' <see cref="MeasurementsEnded"/>.
    ''' </summary>
    ''' <remarks>A worker's thread: below normal, the show's threads come first.</remarks>
    Private Sub MeasureQueued(request As (FileName As String, Timestamp As Date), token As CancellationToken)
        Dim waiting As IList(Of Action) = Array.Empty(Of Action)()

        Try
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal

            Try
                Measure(request.FileName, request.Timestamp, token)
            Finally
                waiting = TakeWaiting(GetWaitKey(request.FileName, request.Timestamp))
            End Try

            For Each ended In waiting
                ended()
            Next
        Finally
            EndMeasurement()
        End Try
    End Sub


    ''' <summary>
    ''' The measurement has ended: it is no longer queued, and those who waited for it are taken off the list.
    ''' </summary>
    ''' <returns>Their callbacks, none when nobody waited</returns>
    Private Function TakeWaiting(key As String) As IList(Of Action)
        Dim waiting As List(Of Action) = Nothing

        SyncLock mWaiting
            mQueued.Remove(key)
            If Not mWaiting.TryGetValue(key, waiting) Then Return Array.Empty(Of Action)()

            mWaiting.Remove(key)
        End SyncLock

        Return waiting
    End Function


    ''' <summary>
    ''' One measurement and its callbacks are done; after the last one of a pass <see cref="MeasurementsEnded"/> is
    ''' raised.
    ''' </summary>
    Private Sub EndMeasurement()
        Dim isLast As Boolean

        SyncLock mWaiting
            mBusyCount -= 1
            isLast = mBusyCount = 0
        End SyncLock

        If isLast Then
            RaiseEvent MeasurementsEnded(Me, EventArgs.Empty)
        End If
    End Sub


    ''' <summary>
    ''' The key of <see cref="mWaiting"/>: one measurement of one content of the file.
    ''' </summary>
    Private Shared Function GetWaitKey(fileName As String, timestamp As Date) As String
        Return $"{timestamp.Ticks}|{fileName}"
    End Function

#End Region

End Class
