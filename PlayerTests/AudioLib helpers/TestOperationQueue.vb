Imports PlayerActions


''' <summary>
''' Runs the posted operations on the test thread when the test says so.
''' </summary>
Friend Class TestOperationQueue
    Implements IOperationQueue

#Region " Fields "

    Private ReadOnly mOperations As New Queue(Of Action)()

#End Region


#Region " Properties "

    ''' <summary>
    ''' The operations posted and not yet run.
    ''' </summary>
    Public ReadOnly Property Count As Integer
        Get
            Return mOperations.Count
        End Get
    End Property

#End Region


#Region " IsDisposed read-only property "

    Private mIsDisposed As Boolean


    ''' <summary>
    ''' Whether the queue is disposed and accepts no more operations.
    ''' </summary>
    Public ReadOnly Property IsDisposed As Boolean
        Get
            Return mIsDisposed
        End Get
    End Property

#End Region


#Region " IOperationQueue implementation "

    Public Sub Post(operation As Action) Implements IOperationQueue.Post
        If mIsDisposed Then Return

        mOperations.Enqueue(operation)
    End Sub


    Public Sub Dispose() Implements IDisposable.Dispose
        mIsDisposed = True
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Run the oldest operation.
    ''' </summary>
    ''' <returns>False when there was none</returns>
    Public Function RunNext() As Boolean
        If mOperations.Count = 0 Then Return False

        Dim operation = mOperations.Dequeue()

        operation()
        Return True
    End Function


    Public Sub RunAll()
        While RunNext()
        End While
    End Sub

#End Region

End Class
