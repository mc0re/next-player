Imports System.Threading


''' <summary>
''' Tells a worker whether an error is worth reporting: not when it is the same as the one reported last (same type,
''' thrown at the same place), so an operation that fails at every tick is logged and shown once.
''' </summary>
''' <remarks>Any thread; one filter per worker.</remarks>
Public NotInheritable Class RepeatedErrorFilter

#Region " Fields "

    Private ReadOnly mLock As New Object()


    ''' <summary>
    ''' The type and the throw site of the error reported last.
    ''' </summary>
    Private mLastKey As String

#End Region


#Region " API "

    ''' <summary>
    ''' Whether the error differs from the one reported last; if so, it is the last one from now on.
    ''' </summary>
    Public Function IsNew(ex As Exception) As Boolean
        Dim key = GetKey(ex)

        SyncLock mLock
            If key = mLastKey Then Return False

            mLastKey = key
            Return True
        End SyncLock
    End Function


    ''' <summary>
    ''' The failure has stopped repeating: the next error is new, even the same one again.
    ''' </summary>
    Public Sub Forget()
        SyncLock mLock
            mLastKey = Nothing
        End SyncLock
    End Sub


    ''' <summary>
    ''' Whether an exception must end the process rather than be caught by a worker: out of memory, a stack overflow,
    ''' an aborted thread, a memory access violation, also as an inner exception of the one caught.
    ''' </summary>
    Public Shared Function IsFatal(ex As Exception) As Boolean
        Dim current = ex

        While current IsNot Nothing
            If IsFatalType(current) Then Return True

            current = current.InnerException
        End While

        Return False
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Whether the exception itself, not its inner ones, is of a fatal type (see <see cref="IsFatal"/>).
    ''' </summary>
    Private Shared Function IsFatalType(ex As Exception) As Boolean
        Return TypeOf ex Is OutOfMemoryException OrElse
               TypeOf ex Is StackOverflowException OrElse
               TypeOf ex Is ThreadAbortException OrElse
               TypeOf ex Is AccessViolationException
    End Function


    ''' <summary>
    ''' The type of the error and where it was thrown: the method and the place in it.
    ''' </summary>
    Private Shared Function GetKey(ex As Exception) As String
        Dim frame = New Diagnostics.StackTrace(ex, False).GetFrame(0)
        Dim method = If(frame?.GetMethod(), ex.TargetSite)
        Dim site = If(method Is Nothing, String.Empty, $"{method.DeclaringType?.FullName}.{method}")

        Return $"{ex.GetType().FullName}|{site}|{frame?.GetILOffset()}"
    End Function

#End Region

End Class
