Imports System.Collections.Concurrent
Imports System.Diagnostics.CodeAnalysis
Imports System.Threading


''' <summary>
''' This class contains a pool of background threads, which execute queued work.
''' </summary>
Public NotInheritable Class BackgroundWorkerPool(Of TItem)
    Implements IBackgroundWorkerPool(Of TItem)

#Region " Fields "

    ''' <summary>
    ''' A queue of incoming items to process.
    ''' </summary>
    Private ReadOnly mWorkQueue As New BlockingCollection(Of TItem)()


    ''' <summary>
    ''' The items in the queue and in the works, to drop duplicate requests; guarded by <see cref="mLock"/>.
    ''' </summary>
    Private ReadOnly mWorkItemList As New List(Of TItem)()


    ''' <summary>
    ''' A common processing function.
    ''' </summary>
    Private ReadOnly mWorkerMethod As Action(Of TItem, CancellationToken)


    ''' <summary>
    ''' Worker tasks.
    ''' </summary>
    Private ReadOnly mWorkerList As Task()


    ''' <summary>
    ''' To catch redundant calls to dispose
    ''' </summary>
    Private mDisposed As Boolean


    ''' <summary>
    ''' Guards <see cref="mDisposed"/>, <see cref="mWorkItemList"/> and the adding to the queue against a dispose on another thread.
    ''' </summary>
    Private ReadOnly mLock As New Object()


    ''' <summary>
    ''' The token of <see cref="mShutdownToken"/>, still readable after the source is released.
    ''' </summary>
    Private ReadOnly mToken As CancellationToken


    ''' <summary>
    ''' Reports a failed item once while the same failure repeats.
    ''' </summary>
    Private ReadOnly mErrorFilter As New RepeatedErrorFilter()

#End Region


#Region " MaxDegreeOfParallelism read-only property "

    Private mMaxDegreeOfParallelism As Integer


    ''' <summary>
    ''' The maximum amount of tasks, executed in parallel.
    ''' </summary>
    Public ReadOnly Property MaxDegreeOfParallelism As Integer Implements IBackgroundWorkerPool(Of TItem).MaxDegreeOfParallelism
        Get
            Return mMaxDegreeOfParallelism
        End Get
    End Property

#End Region


#Region " ShutdownToken read-only property "

    ''' <summary>
    ''' A cancellation token that is set when the worker has to close.
    ''' </summary>
    Private ReadOnly mShutdownToken As New CancellationTokenSource()


    ''' <summary>
    ''' A cancellation token that is set when the worker has to close.
    ''' </summary>
    ''' <remarks>Readable also after <see cref="Dispose"/>.</remarks>
    Public ReadOnly Property ShutdownToken As CancellationToken Implements IBackgroundWorkerPool(Of TItem).ShutdownToken
        Get
            Return mToken
        End Get
    End Property

#End Region


#Region " PendingCount read-only property "

    ''' <summary>
    ''' The work items queued or running.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Public ReadOnly Property PendingCount As Integer Implements IBackgroundWorkerPool(Of TItem).PendingCount
        Get
            SyncLock mLock
                Return mWorkItemList.Count
            End SyncLock
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Create the default amount of workers (CPU - 1, but at least 1).
    ''' </summary>
    Public Sub New(method As Action(Of TItem, CancellationToken))
        Me.New(Math.Max(1, Environment.ProcessorCount - 1), method)
    End Sub


    ''' <summary>
    ''' Create the given amount of workers.
    ''' </summary>
    ''' <param name="nofTasks">The number of parallel tasks</param>
    Public Sub New(nofTasks As Integer, method As Action(Of TItem, CancellationToken))
        mMaxDegreeOfParallelism = nofTasks
        mWorkerMethod = method
        mToken = mShutdownToken.Token
        mWorkerList = New Task(MaxDegreeOfParallelism - 1) {}

        For i = 0 To MaxDegreeOfParallelism - 1
            mWorkerList(i) = Task.Factory.StartNew(AddressOf Worker, TaskCreationOptions.LongRunning)
        Next
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The main function of each worker: one item after the other until the shutdown.
    ''' </summary>
    ''' <remarks>
    ''' An item that fails is reported (once while the same failure repeats) and the worker goes on with the next one;
    ''' the failed item can be queued again. What must end the process is not caught.
    ''' </remarks>
    <SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes")>
    Private Sub Worker()
        Dim workItem As TItem

        Try
            While mWorkQueue.TryTake(workItem, Timeout.Infinite, mToken)
                Try
                    mWorkerMethod(workItem, mToken)

                Catch ex As OperationCanceledException When mToken.IsCancellationRequested
                    Throw

                Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
                    Forget(workItem)
                    ReportFailure(ex)
                    Continue While
                End Try

                Forget(workItem)
            End While

        Catch ex As OperationCanceledException
            ' Shut down
        End Try
    End Sub


    ''' <summary>
    ''' Take a finished item off the list of queued ones, so it can be asked for again.
    ''' </summary>
    Private Sub Forget(workItem As TItem)
        SyncLock mLock
            If mWorkItemList.Remove(workItem) Then BackgroundWork.Remove(1)
        End SyncLock
    End Sub


    ''' <summary>
    ''' Count the failure as unexpected; trace it with its stack and show it in the message list, unless it is the same
    ''' failure as the last one.
    ''' </summary>
    ''' <remarks>Common has no log of its own: the stack goes to the trace listeners.</remarks>
    Private Sub ReportFailure(ex As Exception)
        InterfaceMapper.GetImplementation(Of IUnexpectedErrorReport)(True)?.Report(
            ex, NameOf(BackgroundWorkerPool(Of TItem)))

        If Not mErrorFilter.IsNew(ex) Then Return

        Trace.TraceError("Background work item failed: {0}", ex)
        InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogFileError(
            "Error in background thread: {0}", ex.Message)
    End Sub


    ''' <summary>
    ''' Release the queue and the token source once every worker has ended; the items that never ran are no longer counted.
    ''' </summary>
    Private Sub ReleaseWhenEnded()
        Task.Factory.ContinueWhenAll(
            mWorkerList,
            Sub(workers)
                SyncLock mLock
                    BackgroundWork.Remove(mWorkItemList.Count)
                    mWorkItemList.Clear()
                End SyncLock

                mWorkQueue.Dispose()
                mShutdownToken.Dispose()
            End Sub)
    End Sub

#End Region


#Region " IBackgroundWorker implementation "

    ''' <summary>
    ''' Executes an asynchronous background operation.
    ''' All exceptions are ignored.
    ''' Don't use async with QueueWorkItem.
    ''' If the work item is long running, it should periodically check the cancellation token to
    ''' check if cancellation is requested.
    ''' </summary>
    ''' <param name="workItem">The item to perform background operation on</param>
    ''' <param name="comparer">To identify and ignore duplicate requests</param>
    ''' <remarks>Any thread. A request to a pool that is disposed (also one disposed meanwhile) is dropped.</remarks>
    Public Sub QueueWorkItem(workItem As TItem, comparer As Func(Of TItem, Boolean)
    ) Implements IBackgroundWorkerPool(Of TItem).QueueWorkItem

        SyncLock mLock
            If mDisposed OrElse mWorkItemList.Any(comparer) Then Return

            mWorkItemList.Add(workItem)
            mWorkQueue.Add(workItem)
            BackgroundWork.Add()
        End SyncLock
    End Sub

#End Region


#Region " IDisposable implementation "

    ''' <summary>
    ''' Take no more items and ask the workers to stop; a job that runs finishes, then the workers end.
    ''' </summary>
    ''' <remarks>Any thread; does not wait for the workers. Their queue and token are released when they have ended.</remarks>
    Public Sub Dispose() Implements IDisposable.Dispose
        SyncLock mLock
            If mDisposed Then Return

            mDisposed = True
            mWorkQueue.CompleteAdding()
        End SyncLock

        mShutdownToken.Cancel()
        ReleaseWhenEnded()
    End Sub

#End Region

End Class
