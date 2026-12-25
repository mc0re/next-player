Imports System.Collections.Concurrent
Imports System.IO
Imports System.Threading
Imports Common


''' <summary>
''' Get file duration.
''' </summary>
''' <remarks>
''' One thread ("Duration measuring") owns the measuring: the requests are queued and measured strictly one at a time,
''' and each result goes to the item it was asked for. A result is dropped when the item's file was replaced since the
''' request; it is applied on the synchronization context of the request (the UI thread), or at once without one.
''' </remarks>
Public NotInheritable Class DurationLibrary

#Region " Constants "

    ''' <summary>
    ''' How long one measurement may take before it counts as failed [ms].
    ''' </summary>
    Private Const MeasureTimeout = 30000

#End Region


#Region " Fields "

    Private Shared ReadOnly sLock As New Object()


    ''' <summary>
    ''' The requests not yet measured; completed for adding by <see cref="Shutdown"/>.
    ''' </summary>
    Private Shared ReadOnly sRequests As New BlockingCollection(Of DurationRequest)()


    ''' <summary>
    ''' The measuring thread, started with the first request.
    ''' </summary>
    Private Shared sWorker As Thread


    ''' <summary>
    ''' The player of the measurement under way.
    ''' </summary>
    Private Shared WithEvents sPlayer As IDurationPlayer


    ''' <summary>
    ''' The measurement under way: the player's events complete it.
    ''' </summary>
    Private Shared sCurrent As DurationRequest

#End Region


#Region " API "

    ''' <summary>
    ''' Get media file duration.
    ''' </summary>
    ''' <remarks>Any thread; the result is applied on the synchronization context current here.</remarks>
    Public Shared Sub GetDuration(Of T As {IInputFile, IDurationElement})(info As T)
        Dim request As New DurationRequest(New DurationLibraryItem(Of T)(info), info.FileName, SynchronizationContext.Current)

        SyncLock sLock
            If sRequests.IsAddingCompleted Then Return

            If sWorker Is Nothing Then
                sWorker = New Thread(AddressOf MeasureAll) With {.IsBackground = True, .Name = "Duration measuring"}
                sWorker.Start()
            End If

            If sRequests.Count = 0 AndAlso sCurrent Is Nothing Then
                InterfaceMapper.GetImplementation(Of IMessageLog)()?.LogDurationWork(True)
            End If

            sRequests.Add(request)
        End SyncLock
    End Sub


    ''' <summary>
    ''' The application is about to close: no more requests are measured, the pending ones are dropped.
    ''' </summary>
    ''' <remarks>Does not wait for the measurement under way.</remarks>
    Public Shared Sub Shutdown()
        SyncLock sLock
            sRequests.CompleteAdding()
            sCurrent?.Done.Set()
            sPlayer?.Dispose()
        End SyncLock
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' The measured file has opened: its duration is known.
    ''' </summary>
    ''' <remarks>Runs on the player's thread.</remarks>
    Private Shared Sub OnMediaOpened(sender As Object, args As EventArgs) Handles sPlayer.MediaOpened
        Dim request = sCurrent
        If request Is Nothing OrElse sender IsNot sPlayer Then Return

        Dim res = sPlayer.NaturalDuration
        sPlayer.Close()
        Complete(request, Sub() ApplyDuration(request, res))
    End Sub


    ''' <summary>
    ''' The measured file could not be opened.
    ''' </summary>
    ''' <remarks>Runs on the player's thread.</remarks>
    Private Shared Sub OnMediaFailed(sender As Object, args As MediaFailedEventArgs) Handles sPlayer.MediaFailed
        Dim request = sCurrent
        If request Is Nothing OrElse sender IsNot sPlayer Then Return

        sPlayer.Close()
        Complete(request, Sub() ApplyFailure(request))
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Measure the requests one after the other until <see cref="Shutdown"/>.
    ''' </summary>
    ''' <remarks>Runs on the measuring thread.</remarks>
    Private Shared Sub MeasureAll()
        For Each request In sRequests.GetConsumingEnumerable()
            Try
                Measure(request)
            Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
                Trace.TraceError($"Duration measuring failed: {ex}")
            End Try

            SyncLock sLock
                If sRequests.Count = 0 AndAlso Not sRequests.IsAddingCompleted Then
                    InterfaceMapper.GetImplementation(Of IMessageLog)()?.LogDurationWork(False)
                End If
            End SyncLock
        Next
    End Sub


    ''' <summary>
    ''' Measure one request and wait for its result; one that takes too long counts as failed.
    ''' </summary>
    ''' <remarks>Runs on the measuring thread.</remarks>
    Private Shared Sub Measure(request As DurationRequest)
        If String.IsNullOrEmpty(request.FileName) OrElse Not File.Exists(request.FileName) Then
            Apply(request, Sub() ApplyFailure(request))
            Return
        End If

        SyncLock sLock
            If sRequests.IsAddingCompleted Then Return

            sPlayer = InterfaceMapper.GetImplementation(Of IDurationPlayer)()
            sCurrent = request
        End SyncLock

        Try
            sPlayer.Open(request.FileName, 0)
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            Complete(request, Sub() ApplyFailure(request))
        End Try

        If Not request.Done.Wait(MeasureTimeout) Then
            Complete(request, Sub() ApplyFailure(request))
        End If

        SyncLock sLock
            sCurrent = Nothing
        End SyncLock
    End Sub


    ''' <summary>
    ''' Give a request its result, once: the first of the player's answer, a failure and the time-out wins.
    ''' </summary>
    Private Shared Sub Complete(request As DurationRequest, applyResult As Action)
        If Interlocked.Exchange(request.IsCompleted, 1) = 1 Then Return

        Apply(request, applyResult)
        request.Done.Set()
    End Sub


    ''' <summary>
    ''' Apply a result on the request's synchronization context, or at once without one.
    ''' </summary>
    Private Shared Sub Apply(request As DurationRequest, applyResult As Action)
        If request.Context Is Nothing Then
            applyResult()
        Else
            request.Context.Post(Sub(s) applyResult(), Nothing)
        End If
    End Sub


    ''' <summary>
    ''' Set the measured duration on the item, unless its file was replaced since the request.
    ''' </summary>
    Private Shared Sub ApplyDuration(request As DurationRequest, res As System.Windows.Duration)
        If Not request.IsStillWanted() Then Return

        request.Item.AsInputFile.IsLoadingFailed = False
        request.Item.AsDuration.HasDuration = res.HasTimeSpan
        request.Item.AsDuration.Duration = If(res.HasTimeSpan, res.TimeSpan, Nothing)
    End Sub


    ''' <summary>
    ''' Mark the item and tell the operator, unless its file was replaced since the request.
    ''' </summary>
    Private Shared Sub ApplyFailure(request As DurationRequest)
        If Not request.IsStillWanted() Then Return

        request.Item.AsInputFile.IsLoadingFailed = True
        request.Item.AsDuration.HasDuration = False
        InterfaceMapper.GetImplementation(Of IMessageLog)()?.LogFileError(
            "Cannot open as audio file '{0}'", request.FileName)
    End Sub

#End Region


#Region " DurationRequest class "

    ''' <summary>
    ''' One request: the item, the file it had when asked, where to apply the result.
    ''' </summary>
    Private NotInheritable Class DurationRequest

        Public ReadOnly Property Item As DurationLibraryItemBase

        Public ReadOnly Property FileName As String

        Public ReadOnly Property Context As SynchronizationContext

        Public ReadOnly Property Done As New ManualResetEventSlim(False)


        ''' <summary>
        ''' 1 once the result is given.
        ''' </summary>
        Public IsCompleted As Integer


        Public Sub New(item As DurationLibraryItemBase, fileName As String, context As SynchronizationContext)
            Me.Item = item
            Me.FileName = fileName
            Me.Context = context
        End Sub


        ''' <summary>
        ''' Whether the item still has the file the request was made for.
        ''' </summary>
        Public Function IsStillWanted() As Boolean
            Return String.Equals(Item.AsInputFile.FileName, FileName, StringComparison.OrdinalIgnoreCase)
        End Function

    End Class

#End Region

End Class
