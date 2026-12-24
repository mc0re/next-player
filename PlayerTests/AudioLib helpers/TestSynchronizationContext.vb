Imports System.Threading


''' <summary>
''' Stands in for the UI thread: posted callbacks wait until the test runs them.
''' </summary>
Friend Class TestSynchronizationContext
    Inherits SynchronizationContext

#Region " Fields "

    Private ReadOnly mCallbacks As New Queue(Of Action)()

#End Region


#Region " Properties "

    ''' <summary>
    ''' The callbacks posted and not yet run.
    ''' </summary>
    Public ReadOnly Property Count As Integer
        Get
            Return mCallbacks.Count
        End Get
    End Property

#End Region


#Region " IsRunning read-only property "

    Private mIsRunning As Boolean


    ''' <summary>
    ''' Whether <see cref="RunAll"/> is running the callbacks.
    ''' </summary>
    Public ReadOnly Property IsRunning As Boolean
        Get
            Return mIsRunning
        End Get
    End Property

#End Region


#Region " SynchronizationContext overrides "

    Public Overrides Sub Post(d As SendOrPostCallback, state As Object)
        mCallbacks.Enqueue(Sub() d(state))
    End Sub


    Public Overrides Sub Send(d As SendOrPostCallback, state As Object)
        Throw New NotSupportedException("The audio manager never sends to the UI thread.")
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Run the callbacks, also those posted meanwhile, with this as the current context.
    ''' </summary>
    Public Sub RunAll()
        Dim previous = Current

        SetSynchronizationContext(Me)
        mIsRunning = True

        Try
            While mCallbacks.Count > 0
                mCallbacks.Dequeue()()
            End While
        Finally
            mIsRunning = False
            SetSynchronizationContext(previous)
        End Try
    End Sub

#End Region

End Class
