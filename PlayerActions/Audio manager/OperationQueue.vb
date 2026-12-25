Imports System.Threading
Imports Common
Imports Serilog


''' <summary>
''' One background thread that runs the posted operations one at a time, in the order they were posted.
''' </summary>
''' <remarks>
''' The thread is a background thread: it never keeps the process alive. An operation that throws is logged and
''' the next one runs.
''' </remarks>
Public NotInheritable Class OperationQueue
    Implements IOperationQueue

#Region " Fields "

    ''' <summary>
    ''' The operations not yet started; also the lock of the queue.
    ''' </summary>
    Private ReadOnly mOperations As New Queue(Of Action)()


    Private ReadOnly mWorker As Thread


    ''' <summary>
    ''' No more posts are accepted; the worker ends when the queue is empty.
    ''' </summary>
    Private mIsClosed As Boolean

#End Region


#Region " Init and clean-up "

    ''' <param name="name">The name of the worker thread, as the debugger shows it</param>
    Public Sub New(name As String)
        mWorker = New Thread(AddressOf Run) With {.IsBackground = True, .Name = name}
        mWorker.Start()
    End Sub


    ''' <summary>
    ''' Accept no more operations; those already posted still run, then the worker ends.
    ''' </summary>
    ''' <remarks>Does not wait for the worker.</remarks>
    Public Sub Dispose() Implements IDisposable.Dispose
        SyncLock mOperations
            mIsClosed = True
            Monitor.PulseAll(mOperations)
        End SyncLock
    End Sub

#End Region


#Region " IOperationQueue implementation "

    ''' <inheritdoc/>
    Public Sub Post(operation As Action) Implements IOperationQueue.Post
        SyncLock mOperations
            If mIsClosed Then Return

            mOperations.Enqueue(operation)
            Monitor.Pulse(mOperations)
        End SyncLock
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Wait until the worker has ended after <see cref="Dispose"/>.
    ''' </summary>
    ''' <returns>False when the worker still runs after <paramref name="timeout"/></returns>
    Public Function WaitUntilEnded(timeout As TimeSpan) As Boolean
        Return mWorker.Join(timeout)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The worker: take the oldest operation and run it, until closed and empty.
    ''' </summary>
    Private Sub Run()
        Do
            Dim operation As Action
            SyncLock mOperations
                While mOperations.Count = 0
                    If mIsClosed Then Return

                    Monitor.Wait(mOperations)
                End While

                operation = mOperations.Dequeue()
            End SyncLock

            ' A backstop: the manager reports the failures of its operations itself; what must end the process does
            Try
                operation()
            Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
                InterfaceMapper.GetImplementation(Of ILogger)(True)?.Error(ex, "Queued operation failed")
                InterfaceMapper.GetImplementation(Of IUnexpectedErrorReport)(True)?.Report(ex, NameOf(OperationQueue))
            End Try
        Loop
    End Sub

#End Region

End Class
