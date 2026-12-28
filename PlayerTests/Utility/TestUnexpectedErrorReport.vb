Imports System.Collections.Concurrent
Imports Common


''' <summary>
''' An unexpected error report that records the reports instead of counting them.
''' </summary>
''' <remarks>Any thread.</remarks>
Friend Class TestUnexpectedErrorReport
    Implements IUnexpectedErrorReport

#Region " Properties "

    ''' <summary>
    ''' The reports in the order they came.
    ''' </summary>
    Public ReadOnly Property Reports As New ConcurrentQueue(Of (Source As String, Failure As Exception))()

#End Region


#Region " IUnexpectedErrorReport implementation "

    Public Sub Report(ex As Exception, source As String) Implements IUnexpectedErrorReport.Report
        Reports.Enqueue((source, ex))
    End Sub

#End Region

End Class
