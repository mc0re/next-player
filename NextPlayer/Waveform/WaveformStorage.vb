Imports System.Collections.Concurrent
Imports System.Threading
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


''' <summary>
''' Calculates and keeps waveforms for audio files.
''' </summary>
''' <remarks>
''' The UI thread only looks up what is known; the disk and the network are asked on the workers: a few threads below
''' normal priority. Each file's last write time is asked once per playlist load (<see cref="ClearCache"/>) or after
''' <see cref="Forget"/>; a file whose place does not answer has no waveform (<see cref="FileTimestampCheck"/>).
''' </remarks>
Public Class WaveformStorage

#Region " GeometryUpdated events "

    ''' <summary>
    ''' A waveform of the file was computed.
    ''' </summary>
    ''' <remarks>On the UI thread, at Background priority (after input).</remarks>
    Public Shared Event GeometryUpdated(fileName As String)

#End Region


#Region " Constants "

    ''' <summary>
    ''' The waveforms computed at the same time: a few, so that a load leaves the UI and the show alone.
    ''' </summary>
    Private Shared ReadOnly WorkerCount As Integer = Math.Min(4, Math.Max(2, Environment.ProcessorCount \ 4))

#End Region


#Region " Fields "

    Private Shared ReadOnly WorkerPool As IBackgroundWorkerPool(Of GeometryWorkItem)


    Private Shared mReporter As IMessageLog


    ''' <summary>
    ''' The last write time of each file, asked once on a worker; Nothing when its place did not answer.
    ''' </summary>
    Private Shared ReadOnly FileTimes As New ConcurrentDictionary(Of String, Lazy(Of Date?))()

#End Region


#Region " Summary cache "

    ''' <summary>
    ''' The summaries of the files read, by <see cref="GetSummaryKey"/>: read once, drawn at any width.
    ''' </summary>
    Private Shared ReadOnly SummaryCache As New ConcurrentDictionary(Of String, Lazy(Of WaveformSummary))()


    ''' <summary>
    ''' The key of <see cref="SummaryCache"/>: one content of the file.
    ''' </summary>
    Private Shared Function GetSummaryKey(fileName As String, fileTime As Date) As String
        Return $"{fileTime.Ticks}|{fileName}"
    End Function


    ''' <summary>
    ''' The summary of the file's content with this last write time: read now, or taken from the cache (also while
    ''' another worker reads it).
    ''' </summary>
    ''' <remarks>A worker.</remarks>
    Private Shared Function GetSummary(fileName As String, fileTime As Date, cancel As CancellationToken) As WaveformSummary
        Dim entry = SummaryCache.GetOrAdd(
            GetSummaryKey(fileName, fileTime),
            Function(key) New Lazy(Of WaveformSummary)(Function() ReadSummary(fileName, cancel)))

        Dim summary = entry.Value
        mReporter.LogSampleCacheInfo(GetSummaryCacheSize())

        Return summary
    End Function


    ''' <summary>
    ''' The bytes the summaries hold, at most <see cref="Integer.MaxValue"/>.
    ''' </summary>
    Private Shared Function GetSummaryCacheSize() As Integer
        Dim size = SummaryCache.Values.
            Where(Function(entry) entry.IsValueCreated).
            Sum(Function(entry) entry.Value.Size)

        Return CInt(Math.Min(Integer.MaxValue, size))
    End Function


    ''' <summary>
    ''' The summary of the file known now, if any: the last write time asked and the file read.
    ''' </summary>
    ''' <remarks>Any thread; no disk access.</remarks>
    Private Shared Function FindSummary(fileName As String) As WaveformSummary
        Dim fileTime As Lazy(Of Date?) = Nothing
        If Not FileTimes.TryGetValue(fileName, fileTime) OrElse Not fileTime.IsValueCreated Then Return Nothing
        If Not fileTime.Value.HasValue Then Return Nothing

        Dim entry As Lazy(Of WaveformSummary) = Nothing
        If Not SummaryCache.TryGetValue(GetSummaryKey(fileName, fileTime.Value.Value), entry) Then Return Nothing
        If Not entry.IsValueCreated Then Return Nothing

        Return entry.Value
    End Function

#End Region


#Region " Geometry cache "

    ''' <summary>
    ''' Keeps already created geometries.
    ''' </summary>
    Private Shared ReadOnly GeometryCache As New GeometryStorage()

#End Region


#Region " Request statistics "

    Private Shared sRequestCount As Integer


    Private Shared sRequestTicks As Long


    Private Shared sComputedCount As Integer


    ''' <summary>
    ''' The waveform requests (<see cref="GetGeometry"/>) and the time they took, and the waveforms computed, since
    ''' <see cref="ResetRequestStatistics"/>.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public Shared Function GetRequestStatistics() As (Requests As Integer, Milliseconds As Double, Computed As Integer)
        Return (Volatile.Read(sRequestCount),
                Interlocked.Read(sRequestTicks) * 1000.0 / Stopwatch.Frequency,
                Volatile.Read(sComputedCount))
    End Function


    ''' <summary>
    ''' Count the requests and the waveforms computed from zero.
    ''' </summary>
    Public Shared Sub ResetRequestStatistics()
        Interlocked.Exchange(sRequestCount, 0)
        Interlocked.Exchange(sRequestTicks, 0)
        Interlocked.Exchange(sComputedCount, 0)
    End Sub


    ''' <summary>
    ''' The waveforms queued or being computed.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public Shared ReadOnly Property PendingCount As Integer
        Get
            Return WorkerPool.PendingCount
        End Get
    End Property

#End Region


#Region " Get API "

    ''' <summary>
    ''' Get a waveform Geometry for the given audio file.
    ''' If not cached, request processing and return what is known (a figure of another width, or Nothing).
    ''' </summary>
    ''' <remarks>
    ''' Executed in UI thread, without disk or network access. If the waveform is not available, queues its
    ''' computation, which, when finished, raises GeometryUpdated event in UI thread. A file whose place does not
    ''' answer has none (<see cref="FileTimestampCheck"/>).
    ''' </remarks>
    ''' <param name="fileName">Filename to read</param>
    ''' <param name="outWidth">Output window width (for optimization)</param>
    Public Shared Function GetGeometry(fileName As String, outWidth As Integer, disp As Dispatcher) As PathFigure
        Dim started = Stopwatch.GetTimestamp()

        Try
            Return FindGeometry(fileName, outWidth, disp)
        Finally
            Interlocked.Increment(sRequestCount)
            Interlocked.Add(sRequestTicks, Stopwatch.GetTimestamp() - started)
        End Try
    End Function


    ''' <summary>
    ''' The body of <see cref="GetGeometry"/>.
    ''' </summary>
    Private Shared Function FindGeometry(fileName As String, outWidth As Integer, disp As Dispatcher) As PathFigure
        If String.IsNullOrWhiteSpace(fileName) Then Return Nothing

        Dim cacheItem As GeometryStorageItem = Nothing

        If Not GeometryCache.GetFigureFromCache(fileName, outWidth, cacheItem) Then
            If cacheItem Is Nothing Then
                ' No data found
                Dim fig = CreateEmptyWaveform(outWidth)
                cacheItem = GeometryCache.AddFigureToCache(fileName, outWidth, fig)
            End If

            Dim workItem = New GeometryWorkItem With {
                .FileName = fileName,
                .UiDispatcher = disp,
                .Width = outWidth,
                .Output = cacheItem}

            EnqueueTask(workItem)
        End If

        Return cacheItem.Figure
    End Function


    ''' <summary>
    ''' Get a maximum sample for the waveform.
    ''' If not computed yet, return 0.
    ''' </summary>
    ''' <param name="fileName">Filename to read</param>
    ''' <remarks>Any thread; no disk access.</remarks>
    Public Shared Function GetMaxSample(fileName As String) As Single
        If String.IsNullOrWhiteSpace(fileName) Then Return 0

        Dim summary = FindSummary(fileName)
        If summary Is Nothing Then Return 0

        Return summary.MaxSample
    End Function


    ''' <summary>
    ''' Raises GeometryUpdated event on the given dispatcher, at Background priority.
    ''' </summary>
    Public Shared Sub ForceUpdate(filename As String, disp As Dispatcher)
        disp.BeginInvoke(DispatcherPriority.Background, New Action(Sub() RaiseEvent GeometryUpdated(filename)))
    End Sub

#End Region


#Region " Clear API "

    ''' <summary>
    ''' Forget the file times, the summaries and the figures of all files: the next request asks and reads the files
    ''' again.
    ''' </summary>
    ''' <remarks>UI thread. A computation already queued or running for the files forgotten stores nothing.</remarks>
    Public Shared Sub ClearCache()
        FileTimes.Clear()
        SummaryCache.Clear()
        InterfaceMapper.GetImplementation(Of IMessageLog)().LogSampleCacheInfo(0)
        GeometryCache.Clear()
    End Sub


    ''' <summary>
    ''' Forget what is known of the file (a file replaced by one of the same name): the next request asks its time and
    ''' reads it again.
    ''' </summary>
    ''' <remarks>UI thread. A computation already queued or running for it stores nothing.</remarks>
    Public Shared Sub Forget(fileName As String)
        If String.IsNullOrWhiteSpace(fileName) Then Return

        FileTimes.TryRemove(fileName, Nothing)

        For Each key In SummaryCache.Keys.Where(Function(k) k.EndsWith("|" & fileName, StringComparison.Ordinal)).ToList()
            SummaryCache.TryRemove(key, Nothing)
        Next

        GeometryCache.Remove(fileName)
    End Sub

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Kick-start the worker threads.
    ''' </summary>
    Shared Sub New()
        WorkerPool = New BackgroundWorkerPool(Of GeometryWorkItem)(WorkerCount, AddressOf CalculateWaveform)
        InterfaceMapper.SetInstance(WorkerPool)
    End Sub


    ''' <summary>
    ''' Clean up the resources.
    ''' </summary>
    ''' <remarks></remarks>
    Public Shared Sub Cleanup()
        WorkerPool.Dispose()
    End Sub

#End Region


#Region " To queue "

    ''' <summary>
    ''' Add the given task to the queue, unless already there or being processed.
    ''' </summary>
    ''' <remarks>For the same bucket, only get the largest work item</remarks>
    Private Shared Sub EnqueueTask(item As GeometryWorkItem)
        mReporter = InterfaceMapper.GetImplementation(Of IMessageLog)()
        WorkerPool.QueueWorkItem(item, Function(w) w.Output Is item.Output)
    End Sub

#End Region


#Region " From queue "

    ''' <summary>
    ''' Compute one waveform; one asked for a playlist or a file forgotten since is not computed.
    ''' </summary>
    ''' <remarks>A worker, below normal priority: the show's threads and the UI come first.</remarks>
    Private Shared Sub CalculateWaveform(workItem As GeometryWorkItem, cancel As CancellationToken)
        If cancel.IsCancellationRequested Then Return

        Thread.CurrentThread.Priority = ThreadPriority.BelowNormal
        If Not GeometryCache.Contains(workItem.FileName, workItem.Output) Then Return

        mReporter.LogWaveformWork(True)

        Try
            ProcessGeometry(workItem, cancel)
        Catch ex As Exception When Not TypeOf ex Is OperationCanceledException
            mReporter.LogFileError("Exception {0} when processing '{1}'.", ex.Message, workItem.FileName)
        Finally
            mReporter.LogWaveformWork(False)
        End Try
    End Sub


    ''' <summary>
    ''' Process a single geometry request: the file's time (asked once), its summary (read once), the figure at the
    ''' request's width.
    ''' </summary>
    ''' <remarks>A worker.</remarks>
    Private Shared Sub ProcessGeometry(item As GeometryWorkItem, cancel As CancellationToken)
        Dim fileName = item.FileName

        Dim fileTime = FileTimes.GetOrAdd(
            fileName, Function(f) New Lazy(Of Date?)(Function() FileTimestampCheck.Default.GetLastWriteTime(f))).Value

        ' Forgotten while its time was asked: not read
        If Not GeometryCache.Contains(fileName, item.Output) Then Return

        ' A file whose place does not answer has none
        Dim figure As PathFigure = Nothing

        If fileTime.HasValue Then
            Dim summary = GetSummary(fileName, fileTime.Value, cancel)
            figure = PointsToFigure(item.Width, summary.GetPoints(item.Width))
        End If

        ' Forgotten meanwhile: the new request computes it again
        If Not GeometryCache.Contains(fileName, item.Output) Then Return

        item.Output.Figure = figure
        GeometryCache.AddFigureToCache(fileName, item.Width, figure)
        Interlocked.Increment(sComputedCount)

        ForceUpdate(fileName, item.UiDispatcher)
    End Sub

#End Region


#Region " Sample utility "

    ''' <summary>
    ''' Read the file's samples into a summary; an empty one for a missing file or one that cannot be read.
    ''' </summary>
    ''' <remarks>
    ''' A worker. Through the file cache (<see cref="IInputStreamProvider.CreateStream"/>): the file is then in memory
    ''' for playback, also when its place is gone later.
    ''' </remarks>
    Private Shared Function ReadSummary(fname As String, cancel As CancellationToken) As WaveformSummary
        ' 44000-48000 samples/sec
        ' Buffer contains approximatelly 1 second worth of audio
        Const bufLength = 50000

        Dim summary As New WaveformSummary()

        If IO.File.Exists(fname) Then
            Try
                Using wstrm = InterfaceMapper.GetImplementation(Of IInputStreamProvider)().CreateStream(fname)
                    Dim sp = wstrm.ToSampleProvider()
                    Dim buffer(bufLength - 1) As Single
                    Dim lastRead As Integer

                    Do
                        cancel.ThrowIfCancellationRequested()
                        lastRead = sp.Read(buffer, 0, bufLength)
                        summary.Add(buffer, lastRead)
                    Loop Until lastRead = 0
                End Using

            Catch ex As Exception When Not TypeOf ex Is OperationCanceledException
                InterfaceMapper.GetImplementation(Of IMessageLog)().LogFileError(ex.Message)
                summary = New WaveformSummary()
            End Try
        End If

        summary.Complete()
        Return summary
    End Function


    ''' <summary>
    ''' Add the points as LineSegments.
    ''' </summary>
    ''' <returns>A new freezed PathFigure</returns>
    Private Shared Function PointsToFigure(outWidth As Integer, pointList As IEnumerable(Of Point)) As PathFigure
        Dim fig As New PathFigure() With {
            .IsClosed = True
        }

        Dim maxX = 0

        If pointList.Any() Then
            fig.StartPoint = pointList.First()
            Dim lines = From pt In pointList Select New LineSegment(pt, True)
            maxX = CInt((From pt In pointList Select pt.X).Max())
            fig.Segments = New PathSegmentCollection(lines)
        Else
            fig.StartPoint = New Point(0, 0)
        End If

        If maxX < outWidth Then
            fig.Segments.Add(New LineSegment(New Point(maxX, 0), False))
            fig.Segments.Add(New LineSegment(New Point(outWidth, 0), True))
        End If

        fig.Freeze()

        Return fig
    End Function


    ''' <summary>
    ''' Create an "empty" figure.
    ''' </summary>
    Private Shared Function CreateEmptyWaveform(outWidth As Integer) As PathFigure
        Return PointsToFigure(outWidth, Array.Empty(Of Point)())
    End Function

#End Region

End Class
