Imports System.Threading


''' <summary>
''' The work items of all <see cref="BackgroundWorkerPool(Of TItem)"/>s of the process that wait or run.
''' </summary>
''' <remarks>Any thread.</remarks>
Public NotInheritable Class BackgroundWork

#Region " Fields "

    Private Shared sPendingCount As Integer

#End Region


#Region " Properties "

    ''' <summary>
    ''' The work items queued or running in all pools.
    ''' </summary>
    Public Shared ReadOnly Property PendingCount As Integer
        Get
            Return Volatile.Read(sPendingCount)
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Private Sub New()
        ' Shared members only
    End Sub

#End Region


#Region " API "

    Friend Shared Sub Add()
        Interlocked.Increment(sPendingCount)
    End Sub


    Friend Shared Sub Remove(count As Integer)
        Interlocked.Add(sPendingCount, -count)
    End Sub

#End Region

End Class
